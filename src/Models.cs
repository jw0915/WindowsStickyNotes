using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Windows.Media;
using Microsoft.Win32;

namespace WindowsStickyNotes
{
    [DataContract]
    public class TodoItemData
    {
        [DataMember]
        public string Id { get; set; }

        [DataMember]
        public string Text { get; set; }

        [DataMember]
        public bool IsDone { get; set; }

        [DataMember]
        public bool IsImportant { get; set; }

        public TodoItemData()
        {
            Id = Guid.NewGuid().ToString("N");
            Text = string.Empty;
            IsDone = false;
            IsImportant = false;
        }
    }

    [DataContract]
    public class StickyNoteData
    {
        [DataMember]
        public string Id { get; set; }

        [DataMember]
        public string Title { get; set; }

        [DataMember]
        public string ThemeKey { get; set; }

        [DataMember]
        public bool IsPinned { get; set; }

        [DataMember]
        public double Left { get; set; }

        [DataMember]
        public double Top { get; set; }

        [DataMember]
        public double Width { get; set; }

        [DataMember]
        public double Height { get; set; }

        [DataMember]
        public List<TodoItemData> Items { get; set; }

        public StickyNoteData()
        {
            Id = Guid.NewGuid().ToString("N");
            Title = "便利貼";
            ThemeKey = "yellow";
            IsPinned = false;
            Left = 120;
            Top = 120;
            Width = 310;
            Height = 360;
            Items = new List<TodoItemData>();
        }
    }

    [DataContract]
    public class AppData
    {
        [DataMember]
        public List<StickyNoteData> Notes { get; set; }

        [DataMember]
        public bool? PinOnAutoStart { get; set; }

        public AppData()
        {
            Notes = new List<StickyNoteData>();
            PinOnAutoStart = true;
        }
    }

    public class NoteTheme
    {
        public string Key { get; private set; }
        public string DisplayName { get; private set; }
        public string BodyHex { get; private set; }
        public string HeaderHex { get; private set; }
        public string BorderHex { get; private set; }
        public string AccentHex { get; private set; }
        public string InputBgHex { get; private set; }
        public string ItemHoverHex { get; private set; }

        public SolidColorBrush BodyBrush { get; private set; }
        public SolidColorBrush HeaderBrush { get; private set; }
        public SolidColorBrush BorderBrush { get; private set; }
        public SolidColorBrush AccentBrush { get; private set; }
        public SolidColorBrush InputBgBrush { get; private set; }
        public SolidColorBrush ItemHoverBrush { get; private set; }

        public NoteTheme(string key, string displayName, string bodyHex, string headerHex,
            string borderHex, string accentHex, string inputBgHex, string itemHoverHex)
        {
            Key = key;
            DisplayName = displayName;
            BodyHex = bodyHex;
            HeaderHex = headerHex;
            BorderHex = borderHex;
            AccentHex = accentHex;
            InputBgHex = inputBgHex;
            ItemHoverHex = itemHoverHex;

            BodyBrush = CreateBrush(bodyHex);
            HeaderBrush = CreateBrush(headerHex);
            BorderBrush = CreateBrush(borderHex);
            AccentBrush = CreateBrush(accentHex);
            InputBgBrush = CreateBrush(inputBgHex);
            ItemHoverBrush = CreateBrush(itemHoverHex);
        }

        public static SolidColorBrush CreateBrush(string hex)
        {
            Color c = (Color)ColorConverter.ConvertFromString(hex);
            SolidColorBrush b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }
    }

    public static class ThemeCatalog
    {
        public static readonly List<NoteTheme> All = new List<NoteTheme>
        {
            new NoteTheme("yellow", "鵝黃", "#FFFDF0", "#FFF3B0", "#E6D37A", "#D98200", "#FFFFFF", "#FFF7CC"),
            new NoteTheme("pink",   "櫻花粉", "#FFF5F8", "#FFD6E3", "#EAB3C6", "#D81B60", "#FFFFFF", "#FFE8F0"),
            new NoteTheme("blue",   "天空藍", "#F2F8FF", "#CBE3FF", "#9EC5F0", "#1976D2", "#FFFFFF", "#E3F0FF"),
            new NoteTheme("green",  "薄荷綠", "#F3FBF4", "#CBEFD1", "#9FD4A7", "#2E7D32", "#FFFFFF", "#E3F6E6"),
            new NoteTheme("purple", "薰衣草", "#F9F4FC", "#E7D1F5", "#C9A8DF", "#7B1FA2", "#FFFFFF", "#F1E3FA"),
            new NoteTheme("white",  "極簡白", "#FFFFFF", "#F1F3F5", "#D0D7DE", "#495057", "#F8F9FA", "#F1F3F5")
        };

        public static NoteTheme GetByKey(string key)
        {
            if (!string.IsNullOrEmpty(key))
            {
                for (int i = 0; i < All.Count; i++)
                {
                    if (string.Equals(All[i].Key, key, StringComparison.OrdinalIgnoreCase))
                    {
                        return All[i];
                    }
                }
            }
            return All[0];
        }

        public static NoteTheme GetByIndex(int index)
        {
            if (index < 0) index = 0;
            return All[index % All.Count];
        }
    }

    public static class DataStore
    {
        private static readonly object _lock = new object();

        public static string GetStorageDirectory()
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string dir = Path.Combine(appData, "WindowsStickyNotes");
            if (!Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
            return dir;
        }

        public static string GetStoragePath()
        {
            return Path.Combine(GetStorageDirectory(), "notes.json");
        }

        private static void MigrateLegacyNotesIfNeeded(string targetPath)
        {
            try
            {
                if (File.Exists(targetPath)) return;

                string asmLocation = System.Reflection.Assembly.GetExecutingAssembly().Location;
                string exeDir = !string.IsNullOrEmpty(asmLocation)
                    ? Path.GetDirectoryName(asmLocation)
                    : AppDomain.CurrentDomain.BaseDirectory;
                if (string.IsNullOrEmpty(exeDir)) return;

                string legacyPath = Path.Combine(exeDir, "notes.json");
                if (string.Equals(legacyPath, targetPath, StringComparison.OrdinalIgnoreCase)) return;

                if (File.Exists(legacyPath))
                {
                    File.Copy(legacyPath, targetPath, false);
                    try { File.Delete(legacyPath); } catch { }
                }
            }
            catch
            {
            }
        }

        public static AppData Load()
        {
            lock (_lock)
            {
                string path = GetStoragePath();
                MigrateLegacyNotesIfNeeded(path);
                if (!File.Exists(path))
                {
                    return null;
                }

                try
                {
                    byte[] bytes = File.ReadAllBytes(path);
                    int offset = 0;
                    if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
                    {
                        offset = 3;
                    }
                    using (MemoryStream ms = new MemoryStream(bytes, offset, bytes.Length - offset))
                    {
                        DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(AppData));
                        AppData data = ser.ReadObject(ms) as AppData;
                        if (data != null && data.Notes != null)
                        {
                            for (int i = 0; i < data.Notes.Count; i++)
                            {
                                if (data.Notes[i].Items == null)
                                {
                                    data.Notes[i].Items = new List<TodoItemData>();
                                }
                                if (string.IsNullOrEmpty(data.Notes[i].Id))
                                {
                                    data.Notes[i].Id = Guid.NewGuid().ToString("N");
                                }
                            }
                            return data;
                        }
                    }
                }
                catch
                {
                }
                return null;
            }
        }

        public static void Save(AppData data)
        {
            if (data == null) return;
            lock (_lock)
            {
                try
                {
                    string path = GetStoragePath();
                    string dir = Path.GetDirectoryName(path);
                    if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    {
                        Directory.CreateDirectory(dir);
                    }

                    string tempPath = path + ".tmp";
                    using (MemoryStream ms = new MemoryStream())
                    {
                        DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(AppData));
                        ser.WriteObject(ms, data);
                        File.WriteAllBytes(tempPath, ms.ToArray());
                    }

                    if (File.Exists(path))
                    {
                        File.Copy(tempPath, path, true);
                        File.Delete(tempPath);
                    }
                    else
                    {
                        File.Move(tempPath, path);
                    }
                }
                catch
                {
                }
            }
        }
    }

    public static class AutoStartManager
    {
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ValueName = "WindowsStickyNotes";
        public const string AutoStartArg = "--autostart";

        public static string GetExecutablePath()
        {
            string loc = System.Reflection.Assembly.GetExecutingAssembly().Location;
            if (!string.IsNullOrEmpty(loc))
            {
                return loc;
            }
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "StickyNotes.exe");
        }

        public static string BuildRunCommand()
        {
            return string.Format("\"{0}\" {1}", GetExecutablePath(), AutoStartArg);
        }

        public static bool IsEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false))
                {
                    if (key == null) return false;
                    object val = key.GetValue(ValueName);
                    string str = val as string;
                    return !string.IsNullOrWhiteSpace(str);
                }
            }
            catch
            {
                return false;
            }
        }

        public static bool SetEnabled(bool enable, out string errorMessage)
        {
            errorMessage = null;
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, true))
                {
                    if (key == null)
                    {
                        using (RegistryKey created = Registry.CurrentUser.CreateSubKey(RunKeyPath))
                        {
                            if (created == null)
                            {
                                errorMessage = "無法存取 Windows 開機啟動登錄檔。";
                                return false;
                            }
                            if (enable)
                            {
                                created.SetValue(ValueName, BuildRunCommand(), RegistryValueKind.String);
                            }
                        }
                        return true;
                    }

                    if (enable)
                    {
                        key.SetValue(ValueName, BuildRunCommand(), RegistryValueKind.String);
                    }
                    else
                    {
                        key.DeleteValue(ValueName, false);
                    }
                    return true;
                }
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
                return false;
            }
        }

        public static void SyncPathIfEnabled()
        {
            try
            {
                if (!IsEnabled()) return;
                string expected = BuildRunCommand();
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, true))
                {
                    if (key == null) return;
                    string current = key.GetValue(ValueName) as string;
                    if (!string.Equals(current, expected, StringComparison.OrdinalIgnoreCase))
                    {
                        key.SetValue(ValueName, expected, RegistryValueKind.String);
                    }
                }
            }
            catch
            {
            }
        }
    }
}
