using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace WindowsStickyNotes
{
    public class ManagerWindow : Window
    {
        private readonly StickyNoteController _controller;
        private TextBox _countBox;
        private CheckBox _autoStartCheck;
        private CheckBox _pinOnAutoStartCheck;
        private TextBlock _autoStartHint;
        private StackPanel _notesListPanel;
        private TextBlock _summaryText;
        private bool _isRefreshing;

        public ManagerWindow(StickyNoteController controller)
        {
            _controller = controller;

            Title = "便利貼總管 — 自訂張數與啟動設定";
            Width = 450;
            Height = 610;
            MinWidth = 390;
            MinHeight = 480;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = NoteTheme.CreateBrush("#F7F8FA");
            FontFamily = UiHelper.DefaultFont;
            Topmost = true;
            if (controller != null && controller.WindowIcon != null)
            {
                Icon = controller.WindowIcon;
            }

            BuildUi();
            RefreshView();
        }

        private void BuildUi()
        {
            Grid root = new Grid();
            root.Margin = new Thickness(16);
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Count section
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Auto-start section
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Quick actions
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Notes list
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Bottom footer

            // 1. Custom Sticky Note Count Card
            Border countCard = new Border();
            countCard.Background = Brushes.White;
            countCard.BorderBrush = NoteTheme.CreateBrush("#E1E4E8");
            countCard.BorderThickness = new Thickness(1);
            countCard.CornerRadius = new CornerRadius(10);
            countCard.Padding = new Thickness(14);
            countCard.Margin = new Thickness(0, 0, 0, 12);

            StackPanel countStack = new StackPanel();

            TextBlock titleLbl = new TextBlock
            {
                Text = "自訂便利貼張數",
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                Foreground = NoteTheme.CreateBrush("#222222")
            };
            countStack.Children.Add(titleLbl);

            TextBlock descLbl = new TextBlock
            {
                Text = "直接輸入想要的張數（1 ～ 20 張），按「套用張數」立即調整桌面上的便利貼。",
                FontSize = 12,
                Foreground = NoteTheme.CreateBrush("#666666"),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 4, 0, 10)
            };
            countStack.Children.Add(descLbl);

            // Stepper + Apply row
            StackPanel stepperRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };

            Button minusBtn = CreateSecondaryButton("－", 34, 32);
            minusBtn.FontWeight = FontWeights.Bold;
            minusBtn.Click += delegate { AdjustInputCount(-1); };
            stepperRow.Children.Add(minusBtn);

            _countBox = new TextBox
            {
                Width = 64,
                Height = 32,
                Margin = new Thickness(6, 0, 6, 0),
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                TextAlignment = TextAlignment.Center,
                VerticalContentAlignment = VerticalAlignment.Center,
                BorderBrush = NoteTheme.CreateBrush("#CBD5E1"),
                BorderThickness = new Thickness(1)
            };
            _countBox.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Enter)
                {
                    ApplyInputCount();
                    e.Handled = true;
                }
            };
            stepperRow.Children.Add(_countBox);

            Button plusBtn = CreateSecondaryButton("＋", 34, 32);
            plusBtn.FontWeight = FontWeights.Bold;
            plusBtn.Click += delegate { AdjustInputCount(1); };
            stepperRow.Children.Add(plusBtn);

            TextBlock unitLbl = new TextBlock
            {
                Text = "張",
                FontSize = 13.5,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(8, 0, 12, 0),
                Foreground = NoteTheme.CreateBrush("#444444")
            };
            stepperRow.Children.Add(unitLbl);

            Button applyBtn = CreatePrimaryButton("套用張數", "#1976D2");
            applyBtn.Height = 32;
            applyBtn.Padding = new Thickness(14, 0, 14, 0);
            applyBtn.Click += delegate { ApplyInputCount(); };
            stepperRow.Children.Add(applyBtn);

            countStack.Children.Add(stepperRow);

            // Quick preset buttons (1, 2, 3, 4, 6)
            StackPanel presetRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 10, 0, 0)
            };
            presetRow.Children.Add(new TextBlock
            {
                Text = "快速設定：",
                FontSize = 12,
                Foreground = NoteTheme.CreateBrush("#666666"),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 6, 0)
            });

            int[] presets = new int[] { 1, 2, 3, 4, 6 };
            for (int i = 0; i < presets.Length; i++)
            {
                int presetVal = presets[i];
                Button pb = CreateSecondaryButton(string.Format("{0} 張", presetVal), 46, 26);
                pb.FontSize = 12;
                pb.Margin = new Thickness(0, 0, 6, 0);
                pb.Click += delegate
                {
                    _countBox.Text = presetVal.ToString();
                    ApplyInputCount();
                };
                presetRow.Children.Add(pb);
            }
            countStack.Children.Add(presetRow);

            countCard.Child = countStack;
            Grid.SetRow(countCard, 0);
            root.Children.Add(countCard);

            // 1.5 Windows Auto-Start Settings Card
            Border startupCard = new Border();
            startupCard.Background = Brushes.White;
            startupCard.BorderBrush = NoteTheme.CreateBrush("#E1E4E8");
            startupCard.BorderThickness = new Thickness(1);
            startupCard.CornerRadius = new CornerRadius(10);
            startupCard.Padding = new Thickness(14, 11, 14, 11);
            startupCard.Margin = new Thickness(0, 0, 0, 12);

            StackPanel startupStack = new StackPanel();
            startupStack.Children.Add(new TextBlock
            {
                Text = "開機啟動設定",
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Foreground = NoteTheme.CreateBrush("#222222"),
                Margin = new Thickness(0, 0, 0, 6)
            });

            _autoStartCheck = new CheckBox
            {
                Content = "隨 Windows 一起啟動",
                FontSize = 13,
                Foreground = NoteTheme.CreateBrush("#222222"),
                Cursor = Cursors.Hand,
                Margin = new Thickness(0, 2, 0, 5)
            };
            _autoStartCheck.Click += delegate
            {
                if (_isRefreshing) return;
                bool wantEnable = _autoStartCheck.IsChecked == true;
                string err;
                if (!_controller.SetAutoStartEnabled(wantEnable, out err))
                {
                    MessageBox.Show(this, "無法變更開機自動啟動設定：\n" + err, "開機啟動設定", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
                RefreshView();
            };
            startupStack.Children.Add(_autoStartCheck);

            _pinOnAutoStartCheck = new CheckBox
            {
                Content = "隨 Windows 啟動時，預設將所有便利貼釘選置頂",
                FontSize = 12.5,
                Foreground = NoteTheme.CreateBrush("#444444"),
                Cursor = Cursors.Hand,
                Margin = new Thickness(20, 0, 0, 4)
            };
            _pinOnAutoStartCheck.Click += delegate
            {
                if (_isRefreshing) return;
                _controller.SetPinOnAutoStart(_pinOnAutoStartCheck.IsChecked == true);
                RefreshView();
            };
            startupStack.Children.Add(_pinOnAutoStartCheck);

            _autoStartHint = new TextBlock
            {
                FontSize = 11.5,
                Foreground = NoteTheme.CreateBrush("#666666"),
                Margin = new Thickness(20, 2, 0, 0),
                TextWrapping = TextWrapping.Wrap
            };
            startupStack.Children.Add(_autoStartHint);

            startupCard.Child = startupStack;
            Grid.SetRow(startupCard, 1);
            root.Children.Add(startupCard);

            // 2. Quick Layout & Pin Actions
            WrapPanel actionsWrap = new WrapPanel { Margin = new Thickness(0, 0, 0, 10) };

            Button arrangeBtn = CreateSecondaryButton("整齊排列全部便利貼", double.NaN, 30);
            arrangeBtn.Padding = new Thickness(10, 0, 10, 0);
            arrangeBtn.Margin = new Thickness(0, 0, 8, 6);
            arrangeBtn.Click += delegate { _controller.ArrangeNotesNeatly(); };
            actionsWrap.Children.Add(arrangeBtn);

            Button pinAllBtn = CreateSecondaryButton("全部置頂", double.NaN, 30);
            pinAllBtn.Padding = new Thickness(10, 0, 10, 0);
            pinAllBtn.Margin = new Thickness(0, 0, 8, 6);
            pinAllBtn.Click += delegate { _controller.SetAllPinned(true); };
            actionsWrap.Children.Add(pinAllBtn);

            Button unpinAllBtn = CreateSecondaryButton("全部取消置頂", double.NaN, 30);
            unpinAllBtn.Padding = new Thickness(10, 0, 10, 0);
            unpinAllBtn.Margin = new Thickness(0, 0, 0, 6);
            unpinAllBtn.Click += delegate { _controller.SetAllPinned(false); };
            actionsWrap.Children.Add(unpinAllBtn);

            Grid.SetRow(actionsWrap, 2);
            root.Children.Add(actionsWrap);

            // 3. Current Notes List
            Border listCard = new Border();
            listCard.Background = Brushes.White;
            listCard.BorderBrush = NoteTheme.CreateBrush("#E1E4E8");
            listCard.BorderThickness = new Thickness(1);
            listCard.CornerRadius = new CornerRadius(10);
            listCard.Padding = new Thickness(10);

            DockPanel listDock = new DockPanel();
            _summaryText = new TextBlock
            {
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = NoteTheme.CreateBrush("#444444"),
                Margin = new Thickness(4, 0, 4, 8)
            };
            DockPanel.SetDock(_summaryText, Dock.Top);
            listDock.Children.Add(_summaryText);

            ScrollViewer sv = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
            };
            _notesListPanel = new StackPanel();
            sv.Content = _notesListPanel;
            listDock.Children.Add(sv);

            listCard.Child = listDock;
            Grid.SetRow(listCard, 3);
            root.Children.Add(listCard);

            // 4. Footer
            DockPanel footer = new DockPanel { Margin = new Thickness(0, 12, 0, 0) };

            Button exitBtn = CreateSecondaryButton("結束程式", double.NaN, 30);
            exitBtn.Padding = new Thickness(12, 0, 12, 0);
            exitBtn.Foreground = NoteTheme.CreateBrush("#C62828");
            exitBtn.Click += delegate { _controller.ExitApplication(); };
            DockPanel.SetDock(exitBtn, Dock.Left);
            footer.Children.Add(exitBtn);

            Button closeBtn = CreatePrimaryButton("完成", "#455A64");
            closeBtn.Height = 30;
            closeBtn.Padding = new Thickness(18, 0, 18, 0);
            closeBtn.Click += delegate { Hide(); };
            DockPanel.SetDock(closeBtn, Dock.Right);
            footer.Children.Add(closeBtn);

            footer.Children.Add(new TextBlock()); // spacer
            Grid.SetRow(footer, 4);
            root.Children.Add(footer);

            Content = root;

            Closing += delegate(object s, System.ComponentModel.CancelEventArgs e)
            {
                if (!_controller.IsExiting)
                {
                    e.Cancel = true;
                    Hide();
                }
            };
        }

        private void AdjustInputCount(int delta)
        {
            int val;
            if (!int.TryParse(_countBox.Text, out val))
            {
                val = _controller.NoteCount;
            }
            val += delta;
            if (val < 1) val = 1;
            if (val > 20) val = 20;
            _countBox.Text = val.ToString();
        }

        private void ApplyInputCount()
        {
            int target;
            if (!int.TryParse(_countBox.Text, out target) || target < 1 || target > 20)
            {
                MessageBox.Show(this, "請輸入 1 到 20 之間的整數。", "張數設定", MessageBoxButton.OK, MessageBoxImage.Information);
                _countBox.Text = _controller.NoteCount.ToString();
                return;
            }

            _controller.SetNoteCount(target, this);
            RefreshView();
        }

        public void RefreshView()
        {
            _isRefreshing = true;
            try
            {
                bool autoOn = _controller.IsAutoStartEnabled;
                if (_autoStartCheck != null)
                {
                    _autoStartCheck.IsChecked = autoOn;
                }
                if (_pinOnAutoStartCheck != null)
                {
                    _pinOnAutoStartCheck.IsChecked = _controller.PinOnAutoStart;
                    _pinOnAutoStartCheck.IsEnabled = autoOn;
                    _pinOnAutoStartCheck.Opacity = autoOn ? 1.0 : 0.55;
                }
                if (_autoStartHint != null)
                {
                    if (autoOn)
                    {
                        _autoStartHint.Text = _controller.PinOnAutoStart
                            ? "已啟用：Windows 開機時將自動開啟便利貼，並預設全部釘選置頂。"
                            : "已啟用：Windows 開機時將自動開啟便利貼（沿用上次各張的置頂狀態）。";
                        _autoStartHint.Foreground = NoteTheme.CreateBrush("#2E7D32");
                    }
                    else
                    {
                        _autoStartHint.Text = "目前未啟用開機自動啟動（開啟後預設會在開機時自動釘選置頂）。";
                        _autoStartHint.Foreground = NoteTheme.CreateBrush("#777777");
                    }
                }
            }
            finally
            {
                _isRefreshing = false;
            }

            List<StickyNoteWindow> notes = _controller.GetNotesSnapshot();
            _countBox.Text = notes.Count.ToString();

            int pinnedCount = 0;
            int totalItems = 0;
            for (int i = 0; i < notes.Count; i++)
            {
                if (notes[i].Data.IsPinned) pinnedCount++;
                totalItems += notes[i].Data.Items.Count;
            }
            _summaryText.Text = string.Format("目前便利貼列表（共 {0} 張 · {1} 張置頂 · {2} 個事項）",
                notes.Count, pinnedCount, totalItems);

            _notesListPanel.Children.Clear();
            for (int i = 0; i < notes.Count; i++)
            {
                StickyNoteWindow noteWin = notes[i];
                _notesListPanel.Children.Add(BuildNoteListRow(noteWin));
            }
        }

        private UIElement BuildNoteListRow(StickyNoteWindow noteWin)
        {
            NoteTheme theme = ThemeCatalog.GetByKey(noteWin.Data.ThemeKey);

            Border row = new Border();
            row.Background = theme.BodyBrush;
            row.BorderBrush = theme.BorderBrush;
            row.BorderThickness = new Thickness(1);
            row.CornerRadius = new CornerRadius(7);
            row.Padding = new Thickness(10, 7, 8, 7);
            row.Margin = new Thickness(2, 3, 2, 3);

            DockPanel dock = new DockPanel();

            StackPanel rightControls = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };
            DockPanel.SetDock(rightControls, Dock.Right);

            // Pushpin toggle right in manager
            Button pinBtn = new Button
            {
                Width = 28,
                Height = 28,
                Margin = new Thickness(2, 0, 4, 0),
                Cursor = Cursors.Hand,
                Template = UiHelper.GetPinButtonTemplate(),
                Content = UiHelper.CreatePushpinIcon(noteWin.Data.IsPinned, 15),
                ToolTip = noteWin.Data.IsPinned ? "已置頂（點擊取消置頂）" : "未置頂（點擊置頂）",
                Background = noteWin.Data.IsPinned ? NoteTheme.CreateBrush("#26D93025") : Brushes.Transparent,
                BorderBrush = noteWin.Data.IsPinned ? NoteTheme.CreateBrush("#99D93025") : Brushes.Transparent,
                BorderThickness = new Thickness(1)
            };
            pinBtn.Click += delegate
            {
                noteWin.TogglePin();
                RefreshView();
            };
            rightControls.Children.Add(pinBtn);

            // Focus button
            Button focusBtn = CreateSecondaryButton("顯示", 46, 26);
            focusBtn.FontSize = 11.5;
            focusBtn.Margin = new Thickness(0, 0, 4, 0);
            focusBtn.Click += delegate
            {
                if (noteWin.WindowState == WindowState.Minimized)
                {
                    noteWin.WindowState = WindowState.Normal;
                }
                noteWin.Show();
                noteWin.Activate();
            };
            rightControls.Children.Add(focusBtn);

            // Delete button
            Button delBtn = UiHelper.CreateHeaderIconButton(
                UiHelper.CreateCloseIcon(12, "#B03030"), "刪除此便利貼", 26, 26);
            delBtn.IsEnabled = _controller.NoteCount > 1;
            delBtn.Click += delegate
            {
                if (noteWin.Data.Items.Count > 0)
                {
                    MessageBoxResult r = MessageBox.Show(
                        this,
                        string.Format("「{0}」內還有 {1} 個事項，確定要刪除嗎？", noteWin.Data.Title, noteWin.Data.Items.Count),
                        "確認刪除",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Warning);
                    if (r != MessageBoxResult.Yes) return;
                }
                _controller.RemoveNote(noteWin);
                RefreshView();
            };
            rightControls.Children.Add(delBtn);

            dock.Children.Add(rightControls);

            // Left info
            StackPanel info = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            TextBlock nameTxt = new TextBlock
            {
                Text = string.IsNullOrEmpty(noteWin.Data.Title) ? "未命名便利貼" : noteWin.Data.Title,
                FontSize = 13.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = NoteTheme.CreateBrush("#222222"),
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            info.Children.Add(nameTxt);

            int done = 0;
            for (int k = 0; k < noteWin.Data.Items.Count; k++)
            {
                if (noteWin.Data.Items[k].IsDone) done++;
            }
            TextBlock subTxt = new TextBlock
            {
                Text = string.Format("{0} 個事項（已完成 {1}）{2}{3}",
                    noteWin.Data.Items.Count,
                    done,
                    noteWin.Data.IsPinned ? " · 已置頂" : "",
                    noteWin.WindowState == WindowState.Minimized ? " · 已最小化" : ""),
                FontSize = 11.5,
                Foreground = NoteTheme.CreateBrush("#666666")
            };
            info.Children.Add(subTxt);

            dock.Children.Add(info);
            row.Child = dock;
            return row;
        }

        private Button CreatePrimaryButton(string text, string bgHex)
        {
            Button btn = new Button
            {
                Content = text,
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = Brushes.White,
                Background = NoteTheme.CreateBrush(bgHex),
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand,
                Template = UiHelper.GetPillButtonTemplate()
            };
            return btn;
        }

        private Button CreateSecondaryButton(string text, double width, double height)
        {
            Button btn = new Button
            {
                Content = text,
                Height = height,
                FontSize = 12.5,
                Foreground = NoteTheme.CreateBrush("#333333"),
                Background = NoteTheme.CreateBrush("#EEF1F5"),
                BorderBrush = NoteTheme.CreateBrush("#D0D7DE"),
                BorderThickness = new Thickness(1),
                Cursor = Cursors.Hand,
                Template = UiHelper.GetPillButtonTemplate()
            };
            if (!double.IsNaN(width))
            {
                btn.Width = width;
            }
            return btn;
        }
    }
}
