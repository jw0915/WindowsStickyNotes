using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace WindowsStickyNotes
{
    public class StickyNoteController
    {
        private readonly List<StickyNoteWindow> _windows = new List<StickyNoteWindow>();
        private ManagerWindow _managerWindow;
        private Forms.NotifyIcon _trayIcon;
        private Forms.ToolStripMenuItem _trayAutoStartItem;
        private Forms.ToolStripMenuItem _trayPinOnAutoStartItem;
        private Icon _generatedTrayIcon;
        private readonly DispatcherTimer _saveTimer;
        private int _nextTitleIndex = 1;

        public System.Windows.Media.ImageSource WindowIcon { get; private set; }
        public bool IsExiting { get; private set; }
        public bool PinOnAutoStart { get; private set; }

        public bool IsAutoStartEnabled
        {
            get { return AutoStartManager.IsEnabled(); }
        }

        public int NoteCount
        {
            get { return _windows.Count; }
        }

        public StickyNoteController()
        {
            PinOnAutoStart = true;
            _saveTimer = new DispatcherTimer();
            _saveTimer.Interval = TimeSpan.FromMilliseconds(350);
            _saveTimer.Tick += delegate
            {
                _saveTimer.Stop();
                SaveNow();
            };
        }

        public void Start()
        {
            Start(false);
        }

        public void Start(bool isAutoStart)
        {
            TryCleanupOldExe();
            AutoStartManager.SyncPathIfEnabled();

            AppData saved = DataStore.Load();
            PinOnAutoStart = (saved != null && saved.PinOnAutoStart.HasValue)
                ? saved.PinOnAutoStart.Value
                : true;

            SetupTrayIcon();

            bool forcePinned = isAutoStart && PinOnAutoStart;

            if (saved != null && saved.Notes != null && saved.Notes.Count > 0)
            {
                _nextTitleIndex = saved.Notes.Count + 1;
                for (int i = 0; i < saved.Notes.Count; i++)
                {
                    if (forcePinned)
                    {
                        saved.Notes[i].IsPinned = true;
                    }
                    CreateWindowFromData(saved.Notes[i]);
                }
                if (forcePinned)
                {
                    ScheduleSave();
                }
            }
            else
            {
                CreateInitialStarterNotes(forcePinned);
                SaveNow();
            }
        }

        public bool SetAutoStartEnabled(bool enable, out string errorMessage)
        {
            bool ok = AutoStartManager.SetEnabled(enable, out errorMessage);
            UpdateTrayAutoStartMenu();
            if (_managerWindow != null && _managerWindow.IsVisible)
            {
                _managerWindow.RefreshView();
            }
            return ok;
        }

        public void SetPinOnAutoStart(bool pin)
        {
            PinOnAutoStart = pin;
            UpdateTrayAutoStartMenu();
            ScheduleSave();
            if (_managerWindow != null && _managerWindow.IsVisible)
            {
                _managerWindow.RefreshView();
            }
        }

        private void CreateInitialStarterNotes(bool forcePinned)
        {
            Rect area = SystemParameters.WorkArea;
            double startX = Math.Max(area.Left + 60, area.Right - 680);
            double startY = area.Top + 60;

            StickyNoteData note1 = new StickyNoteData
            {
                Title = "今日待辦",
                ThemeKey = "yellow",
                IsPinned = true,
                Left = startX,
                Top = startY,
                Width = 310,
                Height = 360
            };
            note1.Items.Add(new TodoItemData { Text = "點擊右上角圖釘可切換置頂狀態", IsDone = false });
            note1.Items.Add(new TodoItemData { Text = "在下方輸入框按 Enter 新增更多事項", IsDone = false });
            note1.Items.Add(new TodoItemData { Text = "點選 ☰ 可自訂要幾張便利貼", IsDone = false });

            StickyNoteData note2 = new StickyNoteData
            {
                Title = "備忘清單",
                ThemeKey = "blue",
                IsPinned = forcePinned,
                Left = startX + 330,
                Top = startY,
                Width = 310,
                Height = 360
            };
            note2.Items.Add(new TodoItemData { Text = "直接點擊事項文字即可修改內容", IsDone = false });
            note2.Items.Add(new TodoItemData { Text = "勾選方框可標記完成事項", IsDone = true });

            _nextTitleIndex = 3;
            CreateWindowFromData(note1);
            CreateWindowFromData(note2);
        }

        private StickyNoteWindow CreateWindowFromData(StickyNoteData data)
        {
            StickyNoteWindow win = new StickyNoteWindow(data, this);
            _windows.Add(win);
            win.Show();
            return win;
        }

        public List<StickyNoteWindow> GetNotesSnapshot()
        {
            return new List<StickyNoteWindow>(_windows);
        }

        public void AddNewNoteNear(StickyNoteWindow reference)
        {
            const double noteW = 320;
            const double noteH = 370;

            double left;
            double top;
            FindNonOverlappingPosition(noteW, noteH, reference, out left, out top);

            NoteTheme theme = ThemeCatalog.GetByIndex(_windows.Count);
            StickyNoteData data = new StickyNoteData
            {
                Title = string.Format("便利貼 {0}", _nextTitleIndex++),
                ThemeKey = theme.Key,
                IsPinned = false,
                Left = left,
                Top = top,
                Width = noteW,
                Height = noteH
            };

            StickyNoteWindow win = CreateWindowFromData(data);
            win.FocusNewItemInput();
            NotifyNoteMetadataChanged();
        }

        public void FindNonOverlappingPosition(double noteW, double noteH, StickyNoteWindow reference, out double bestLeft, out double bestTop)
        {
            Rect area = SystemParameters.WorkArea;
            const double gap = 16;

            List<Rect> occupied = new List<Rect>();
            for (int i = 0; i < _windows.Count; i++)
            {
                StickyNoteWindow w = _windows[i];
                if (w.WindowState == WindowState.Minimized) continue;
                double rw = w.ActualWidth > 0 ? w.ActualWidth : (w.Width > 0 ? w.Width : noteW);
                double rh = w.ActualHeight > 0 ? w.ActualHeight : (w.Height > 0 ? w.Height : noteH);
                occupied.Add(new Rect(w.Left, w.Top, rw, rh));
            }

            double minX = area.Left + gap;
            double minY = area.Top + gap;
            double maxX = Math.Max(minX, area.Right - noteW - gap);
            double maxY = Math.Max(minY, area.Bottom - noteH - gap);

            double refCenterX = reference != null
                ? reference.Left + (reference.Width > 0 ? reference.Width : noteW) / 2.0
                : area.Right - noteW / 2.0 - gap;
            double refCenterY = reference != null
                ? reference.Top + (reference.Height > 0 ? reference.Height : noteH) / 2.0
                : area.Top + noteH / 2.0 + gap;

            // Priority 1: Directly adjacent to the reference note (Right, Left, Below, Above)
            if (reference != null)
            {
                double rw = reference.ActualWidth > 0 ? reference.ActualWidth : (reference.Width > 0 ? reference.Width : noteW);
                double rh = reference.ActualHeight > 0 ? reference.ActualHeight : (reference.Height > 0 ? reference.Height : noteH);
                double[,] adj = new double[,]
                {
                    { reference.Left + rw + gap, reference.Top },
                    { reference.Left - noteW - gap, reference.Top },
                    { reference.Left, reference.Top + rh + gap },
                    { reference.Left, reference.Top - noteH - gap }
                };

                for (int i = 0; i < 4; i++)
                {
                    double cx = adj[i, 0];
                    double cy = adj[i, 1];
                    if (cx >= area.Left + 4 && cx + noteW <= area.Right - 4 &&
                        cy >= area.Top + 4 && cy + noteH <= area.Bottom - 4)
                    {
                        if (ComputeOverlapArea(new Rect(cx, cy, noteW, noteH), occupied, gap * 0.5) <= 0.1)
                        {
                            bestLeft = cx;
                            bestTop = cy;
                            return;
                        }
                    }
                }
            }

            // Priority 2: Search clean non-overlapping positions across the work area,
            // preferring the spot closest to the reference note (or neatly aligned on grid).
            bool foundZeroOverlap = false;
            double bestDist = double.MaxValue;
            double minOverlap = double.MaxValue;
            bestLeft = minX;
            bestTop = minY;

            // Build candidate X and Y coordinates (neat right/left aligned grid + 32px scan)
            List<double> xs = new List<double>();
            List<double> ys = new List<double>();

            for (double x = minX; x <= maxX; x += 32) xs.Add(x);
            if (xs.Count == 0 || xs[xs.Count - 1] < maxX - 4) xs.Add(maxX);

            for (double y = minY; y <= maxY; y += 32) ys.Add(y);
            if (ys.Count == 0 || ys[ys.Count - 1] < maxY - 4) ys.Add(maxY);

            for (int yi = 0; yi < ys.Count; yi++)
            {
                double cy = ys[yi];
                for (int xi = 0; xi < xs.Count; xi++)
                {
                    double cx = xs[xi];
                    Rect cand = new Rect(cx, cy, noteW, noteH);
                    double overlap = ComputeOverlapArea(cand, occupied, 6.0);

                    double ddx = (cx + noteW / 2.0) - refCenterX;
                    double ddy = (cy + noteH / 2.0) - refCenterY;
                    double distSq = ddx * ddx + ddy * ddy;

                    if (overlap <= 0.1)
                    {
                        if (!foundZeroOverlap || distSq < bestDist)
                        {
                            foundZeroOverlap = true;
                            bestDist = distSq;
                            bestLeft = cx;
                            bestTop = cy;
                        }
                    }
                    else if (!foundZeroOverlap)
                    {
                        // Avoid landing on the exact same top-left corner as an existing note
                        double penalty = 0;
                        for (int k = 0; k < occupied.Count; k++)
                        {
                            if (Math.Abs(occupied[k].Left - cx) < 20 && Math.Abs(occupied[k].Top - cy) < 20)
                            {
                                penalty += 50000;
                            }
                        }
                        double score = overlap + penalty;
                        if (score < minOverlap || (Math.Abs(score - minOverlap) < 1.0 && distSq < bestDist))
                        {
                            minOverlap = score;
                            bestDist = distSq;
                            bestLeft = cx;
                            bestTop = cy;
                        }
                    }
                }
            }
        }

        private static double ComputeOverlapArea(Rect candidate, List<Rect> occupied, double padding)
        {
            double total = 0;
            for (int i = 0; i < occupied.Count; i++)
            {
                Rect o = occupied[i];
                double oLeft = o.Left - padding;
                double oTop = o.Top - padding;
                double oRight = o.Right + padding;
                double oBottom = o.Bottom + padding;

                double ix1 = Math.Max(candidate.Left, oLeft);
                double iy1 = Math.Max(candidate.Top, oTop);
                double ix2 = Math.Min(candidate.Right, oRight);
                double iy2 = Math.Min(candidate.Bottom, oBottom);

                if (ix2 > ix1 && iy2 > iy1)
                {
                    total += (ix2 - ix1) * (iy2 - iy1);
                }
            }
            return total;
        }

        public void RemoveNote(StickyNoteWindow win)
        {
            if (win == null) return;
            _windows.Remove(win);
            try
            {
                win.Close();
            }
            catch
            {
            }
            NotifyNoteMetadataChanged();
        }

        public void SetNoteCount(int targetCount, Window dialogOwner)
        {
            if (targetCount < 1) targetCount = 1;
            if (targetCount > 20) targetCount = 20;

            int current = _windows.Count;
            if (targetCount == current) return;

            if (targetCount > current)
            {
                int toAdd = targetCount - current;
                StickyNoteWindow lastCreated = null;
                for (int i = 0; i < toAdd; i++)
                {
                    int idx = _windows.Count;
                    StickyNoteWindow refWin = _windows.Count > 0 ? _windows[_windows.Count - 1] : null;
                    double left;
                    double top;
                    FindNonOverlappingPosition(320, 370, refWin, out left, out top);

                    NoteTheme theme = ThemeCatalog.GetByIndex(idx);
                    StickyNoteData data = new StickyNoteData
                    {
                        Title = string.Format("便利貼 {0}", _nextTitleIndex++),
                        ThemeKey = theme.Key,
                        IsPinned = false,
                        Left = left,
                        Top = top,
                        Width = 320,
                        Height = 370
                    };
                    lastCreated = CreateWindowFromData(data);
                }
                if (lastCreated != null)
                {
                    lastCreated.FocusNewItemInput();
                }
                NotifyNoteMetadataChanged();
            }
            else
            {
                int toRemove = current - targetCount;
                // Prefer removing empty notes from the end first, then remaining from the end
                List<StickyNoteWindow> candidates = new List<StickyNoteWindow>();
                for (int i = _windows.Count - 1; i >= 0 && candidates.Count < toRemove; i--)
                {
                    if (_windows[i].Data.Items.Count == 0)
                    {
                        candidates.Add(_windows[i]);
                    }
                }
                for (int i = _windows.Count - 1; i >= 0 && candidates.Count < toRemove; i--)
                {
                    if (!candidates.Contains(_windows[i]))
                    {
                        candidates.Add(_windows[i]);
                    }
                }

                int nonEmptyCount = 0;
                for (int i = 0; i < candidates.Count; i++)
                {
                    if (candidates[i].Data.Items.Count > 0) nonEmptyCount++;
                }

                if (nonEmptyCount > 0)
                {
                    MessageBoxResult r = MessageBox.Show(
                        dialogOwner,
                        string.Format("將移除 {0} 張便利貼（其中 {1} 張含有待辦事項），確定要套用嗎？",
                            candidates.Count, nonEmptyCount),
                        "確認減少張數",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Warning);
                    if (r != MessageBoxResult.Yes) return;
                }

                for (int i = 0; i < candidates.Count; i++)
                {
                    _windows.Remove(candidates[i]);
                    try { candidates[i].Close(); } catch { }
                }
                NotifyNoteMetadataChanged();
            }
        }

        public void ArrangeNotesNeatly()
        {
            if (_windows.Count == 0) return;

            Rect area = SystemParameters.WorkArea;
            double gap = 16;
            double noteW = 310;
            double noteH = 360;
            int maxCols = Math.Max(1, (int)((area.Width - gap) / (noteW + gap)));

            for (int i = 0; i < _windows.Count; i++)
            {
                int col = i % maxCols;
                int row = i / maxCols;

                double left = area.Left + gap + col * (noteW + gap);
                double top = area.Top + gap + row * (noteH + gap);

                if (top + noteH > area.Bottom)
                {
                    top = area.Top + gap + ((row * 44) % Math.Max(60, (int)(area.Height - noteH)));
                }

                StickyNoteWindow w = _windows[i];
                w.Width = noteW;
                w.Height = noteH;
                w.Left = left;
                w.Top = top;
                if (w.WindowState == WindowState.Minimized) w.WindowState = WindowState.Normal;
                w.Show();
                w.Activate();
            }

            ScheduleSave();
        }

        public void SetAllPinned(bool pinned)
        {
            for (int i = 0; i < _windows.Count; i++)
            {
                _windows[i].SetPinned(pinned);
            }
            NotifyNoteMetadataChanged();
        }

        public void BringAllNotesToFront()
        {
            for (int i = 0; i < _windows.Count; i++)
            {
                StickyNoteWindow w = _windows[i];
                if (w.WindowState == WindowState.Minimized)
                {
                    w.WindowState = WindowState.Normal;
                }
                w.Show();
                w.Activate();
            }
        }

        public void ShowManagerWindow()
        {
            if (_managerWindow == null)
            {
                _managerWindow = new ManagerWindow(this);
            }
            _managerWindow.RefreshView();
            _managerWindow.Show();
            if (_managerWindow.WindowState == WindowState.Minimized)
            {
                _managerWindow.WindowState = WindowState.Normal;
            }
            _managerWindow.Activate();
        }

        public void NotifyNoteMetadataChanged()
        {
            ScheduleSave();
            if (_managerWindow != null && _managerWindow.IsVisible)
            {
                _managerWindow.RefreshView();
            }
        }

        public void ScheduleSave()
        {
            _saveTimer.Stop();
            _saveTimer.Start();
        }

        public void SaveNow()
        {
            AppData data = new AppData();
            data.PinOnAutoStart = PinOnAutoStart;
            for (int i = 0; i < _windows.Count; i++)
            {
                StickyNoteWindow w = _windows[i];
                if (w.WindowState == WindowState.Normal)
                {
                    w.Data.Left = w.Left;
                    w.Data.Top = w.Top;
                    w.Data.Width = w.Width;
                    w.Data.Height = w.Height;
                }
                data.Notes.Add(w.Data);
            }
            DataStore.Save(data);
        }

        private static void TryCleanupOldExe()
        {
            try
            {
                string dir = System.IO.Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location);
                if (!string.IsNullOrEmpty(dir) && System.IO.Directory.Exists(dir))
                {
                    string[] oldFiles = System.IO.Directory.GetFiles(dir, "StickyNotes.old*.exe");
                    for (int i = 0; i < oldFiles.Length; i++)
                    {
                        try { System.IO.File.Delete(oldFiles[i]); } catch { }
                    }
                }
            }
            catch
            {
            }
        }

        private void UpdateTrayAutoStartMenu()
        {
            bool autoOn = IsAutoStartEnabled;
            if (_trayAutoStartItem != null)
            {
                _trayAutoStartItem.Checked = autoOn;
            }
            if (_trayPinOnAutoStartItem != null)
            {
                _trayPinOnAutoStartItem.Checked = PinOnAutoStart;
                _trayPinOnAutoStartItem.Enabled = autoOn;
            }
        }

        private void SetupTrayIcon()
        {
            _generatedTrayIcon = LoadAppIcon();
            try
            {
                BitmapSource bmpSrc = Imaging.CreateBitmapSourceFromHIcon(
                    _generatedTrayIcon.Handle,
                    Int32Rect.Empty,
                    BitmapSizeOptions.FromEmptyOptions());
                bmpSrc.Freeze();
                WindowIcon = bmpSrc;
            }
            catch
            {
            }

            Forms.ContextMenuStrip menu = new Forms.ContextMenuStrip();
            menu.Items.Add("顯示全部便利貼", null, delegate { BringAllNotesToFront(); });
            menu.Items.Add("新增一張便利貼", null, delegate
            {
                StickyNoteWindow last = _windows.Count > 0 ? _windows[_windows.Count - 1] : null;
                AddNewNoteNear(last);
            });
            menu.Items.Add("自訂便利貼張數 / 總管...", null, delegate { ShowManagerWindow(); });
            menu.Items.Add("整齊排列全部便利貼", null, delegate { ArrangeNotesNeatly(); });
            menu.Items.Add(new Forms.ToolStripSeparator());
            menu.Items.Add("全部置頂", null, delegate { SetAllPinned(true); });
            menu.Items.Add("全部取消置頂", null, delegate { SetAllPinned(false); });
            menu.Items.Add(new Forms.ToolStripSeparator());

            _trayAutoStartItem = new Forms.ToolStripMenuItem("隨 Windows 一起啟動");
            _trayAutoStartItem.Click += delegate
            {
                bool target = !IsAutoStartEnabled;
                string err;
                if (!SetAutoStartEnabled(target, out err))
                {
                    MessageBox.Show("設定開機自動啟動失敗：\n" + err, "開機啟動設定", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            };
            menu.Items.Add(_trayAutoStartItem);

            _trayPinOnAutoStartItem = new Forms.ToolStripMenuItem("開機啟動時預設釘選置頂");
            _trayPinOnAutoStartItem.Click += delegate
            {
                SetPinOnAutoStart(!PinOnAutoStart);
            };
            menu.Items.Add(_trayPinOnAutoStartItem);
            UpdateTrayAutoStartMenu();

            menu.Items.Add(new Forms.ToolStripSeparator());
            menu.Items.Add("開啟資料備份資料夾", null, delegate { OpenDataFolder(); });
            menu.Items.Add("結束程式", null, delegate { ExitApplication(); });

            _trayIcon = new Forms.NotifyIcon();
            _trayIcon.Icon = _generatedTrayIcon;
            _trayIcon.Text = "Windows 便利貼（左鍵顯示全部 / 右鍵選單）";
            _trayIcon.ContextMenuStrip = menu;
            _trayIcon.Visible = true;
            _trayIcon.MouseClick += delegate(object s, Forms.MouseEventArgs e)
            {
                if (e.Button == Forms.MouseButtons.Left)
                {
                    BringAllNotesToFront();
                }
            };
            _trayIcon.DoubleClick += delegate { ShowManagerWindow(); };
        }

        private static Icon LoadAppIcon()
        {
            try
            {
                string exePath = AutoStartManager.GetExecutablePath();
                if (!string.IsNullOrEmpty(exePath) && System.IO.File.Exists(exePath))
                {
                    Icon extracted = Icon.ExtractAssociatedIcon(exePath);
                    if (extracted != null)
                    {
                        return extracted;
                    }
                }
            }
            catch
            {
            }
            return CreateStickyNoteTrayIcon();
        }

        private static Icon CreateStickyNoteTrayIcon()
        {
            using (Bitmap bmp = new Bitmap(32, 32))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                // Yellow sticky note square with folded bottom-right corner
                using (SolidBrush bg = new SolidBrush(Color.FromArgb(255, 245, 157)))
                using (SolidBrush header = new SolidBrush(Color.FromArgb(251, 192, 45)))
                using (Pen border = new Pen(Color.FromArgb(180, 130, 0), 1.6f))
                {
                    g.FillRectangle(bg, 3, 3, 26, 26);
                    g.FillRectangle(header, 3, 3, 26, 7);
                    g.DrawRectangle(border, 3, 3, 25, 25);
                }

                // Red pushpin dot on top
                using (SolidBrush pin = new SolidBrush(Color.FromArgb(217, 48, 37)))
                {
                    g.FillEllipse(pin, 13, 4, 6, 6);
                }

                // Little checklist lines
                using (Pen linePen = new Pen(Color.FromArgb(110, 95, 50), 1.8f))
                {
                    g.DrawLine(linePen, 7, 15, 24, 15);
                    g.DrawLine(linePen, 7, 20, 21, 20);
                    g.DrawLine(linePen, 7, 25, 17, 25);
                }

                IntPtr hIcon = bmp.GetHicon();
                try
                {
                    Icon raw = Icon.FromHandle(hIcon);
                    return (Icon)raw.Clone();
                }
                finally
                {
                    NativeMethods.DestroyIcon(hIcon);
                }
            }
        }

        public void OpenDataFolder()
        {
            try
            {
                string dir = DataStore.GetStorageDirectory();
                System.Diagnostics.Process.Start("explorer.exe", dir);
            }
            catch
            {
            }
        }

        public void ExitApplication()
        {
            if (IsExiting) return;
            IsExiting = true;
            _saveTimer.Stop();
            SaveNow();

            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
                _trayIcon = null;
            }
            if (_generatedTrayIcon != null)
            {
                _generatedTrayIcon.Dispose();
                _generatedTrayIcon = null;
            }

            if (_managerWindow != null)
            {
                try { _managerWindow.Close(); } catch { }
            }

            List<StickyNoteWindow> copy = new List<StickyNoteWindow>(_windows);
            for (int i = 0; i < copy.Count; i++)
            {
                try { copy[i].Close(); } catch { }
            }
            _windows.Clear();

            Application.Current.Shutdown();
        }
    }

    internal static class NativeMethods
    {
        [DllImport("user32.dll")]
        internal static extern bool SetProcessDPIAware();

        [DllImport("user32.dll", SetLastError = true)]
        internal static extern bool DestroyIcon(IntPtr hIcon);
    }

    public class Program
    {
        private const string MutexName = "Local\\WindowsStickyNotes_SingleInstance_Mutex";
        private const string ShowEventName = "Local\\WindowsStickyNotes_ShowAll_Event";

        [STAThread]
        public static void Main(string[] args)
        {
            try { NativeMethods.SetProcessDPIAware(); } catch { }

            bool createdNew;
            using (Mutex mutex = new Mutex(true, MutexName, out createdNew))
            {
                if (!createdNew)
                {
                    // Signal existing instance to bring all sticky notes to front
                    try
                    {
                        using (EventWaitHandle ev = EventWaitHandle.OpenExisting(ShowEventName))
                        {
                            ev.Set();
                        }
                    }
                    catch
                    {
                    }
                    return;
                }

                Application app = new Application();
                app.ShutdownMode = ShutdownMode.OnExplicitShutdown;

                StickyNoteController controller = new StickyNoteController();

                // Background listener so re-launching exe brings existing notes to front
                EventWaitHandle showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName);
                Thread waitThread = new Thread(delegate()
                {
                    while (!controller.IsExiting)
                    {
                        if (showEvent.WaitOne(500))
                        {
                            if (controller.IsExiting) break;
                            app.Dispatcher.BeginInvoke(new Action(delegate
                            {
                                controller.BringAllNotesToFront();
                            }));
                        }
                    }
                });
                waitThread.IsBackground = true;
                waitThread.Start();

                bool isAutoStart = false;
                if (args != null)
                {
                    for (int i = 0; i < args.Length; i++)
                    {
                        if (string.Equals(args[i], AutoStartManager.AutoStartArg, StringComparison.OrdinalIgnoreCase))
                        {
                            isAutoStart = true;
                            break;
                        }
                    }
                }

                app.Startup += delegate
                {
                    controller.Start(isAutoStart);
                };

                app.Exit += delegate
                {
                    controller.ExitApplication();
                    try { showEvent.Set(); } catch { }
                    try { showEvent.Dispose(); } catch { }
                };

                app.Run();
            }
        }
    }
}
