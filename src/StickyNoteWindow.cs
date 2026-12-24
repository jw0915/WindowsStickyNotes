using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace WindowsStickyNotes
{
    public class StickyNoteWindow : Window
    {
        public StickyNoteData Data { get; private set; }
        private readonly StickyNoteController _controller;
        private NoteTheme _theme;

        private Border _cardBorder;
        private Border _headerBorder;
        private TextBlock _titleDisplay;
        private TextBox _titleBox;
        private Button _pinButton;
        private Border _pinnedBadge;
        private Button _colorButton;
        private Popup _colorPopup;

        private ScrollViewer _listScrollViewer;
        private StackPanel _itemsPanel;
        private Canvas _dragOverlayCanvas;
        private TextBlock _emptyHint;
        private TextBox _newItemBox;
        private TextBlock _newItemPlaceholder;
        private Button _newItemStarButton;
        private bool _newItemImportant;
        private Button _addItemButton;
        private TextBlock _statusText;
        private Button _clearDoneButton;
        private Border _inputBorder;

        private TodoItemData _dragCandidateItem;
        private Border _dragCandidateRow;
        private Action _dragClickEditAction;
        private Point _dragStartPoint;
        private double _dragGrabOffsetY;
        private double _dragBarHeight;
        private bool _isDraggingItem;
        private int _dragOriginalIndex = -1;
        private int _currentSlotIndex = -1;
        private Border _floatingDragBar;
        private FrameworkElement _dragPlaceholder;

        private bool _isInitializing = true;

        public StickyNoteWindow(StickyNoteData data, StickyNoteController controller)
        {
            Data = data;
            _controller = controller;
            _theme = ThemeCatalog.GetByKey(data.ThemeKey);

            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = true;
            FontFamily = UiHelper.DefaultFont;
            if (controller != null && controller.WindowIcon != null)
            {
                Icon = controller.WindowIcon;
            }

            MinWidth = 290;
            MinHeight = 250;
            Width = Math.Max(MinWidth, data.Width > 0 ? data.Width : 320);
            Height = Math.Max(MinHeight, data.Height > 0 ? data.Height : 370);

            ClampAndSetPosition(data.Left, data.Top);
            Topmost = data.IsPinned;
            Title = string.IsNullOrEmpty(data.Title) ? "便利貼" : data.Title;

            BuildUi();
            ApplyTheme();
            UpdatePinVisual();
            RefreshItems();

            LocationChanged += OnBoundsChanged;
            SizeChanged += OnBoundsChanged;
            StateChanged += delegate { _controller.NotifyNoteMetadataChanged(); };

            _isInitializing = false;
        }

        private void ClampAndSetPosition(double left, double top)
        {
            double vLeft = SystemParameters.VirtualScreenLeft;
            double vTop = SystemParameters.VirtualScreenTop;
            double vRight = vLeft + SystemParameters.VirtualScreenWidth;
            double vBottom = vTop + SystemParameters.VirtualScreenHeight;

            if (double.IsNaN(left) || left < vLeft - 100 || left > vRight - 80)
            {
                left = 100;
            }
            if (double.IsNaN(top) || top < vTop || top > vBottom - 80)
            {
                top = 100;
            }
            Left = left;
            Top = top;
        }

        private void OnBoundsChanged(object sender, EventArgs e)
        {
            if (_isInitializing || WindowState != WindowState.Normal) return;
            Data.Left = Left;
            Data.Top = Top;
            Data.Width = Width;
            Data.Height = Height;
            _controller.ScheduleSave();
        }

        private void BuildUi()
        {
            // Outer margin for soft drop shadow
            Grid rootWrapper = new Grid();
            rootWrapper.Margin = new Thickness(10);

            _cardBorder = new Border();
            _cardBorder.CornerRadius = new CornerRadius(12);
            _cardBorder.BorderThickness = new Thickness(1.2);
            _cardBorder.SnapsToDevicePixels = true;
            _cardBorder.Effect = new DropShadowEffect
            {
                Color = Colors.Black,
                BlurRadius = 14,
                ShadowDepth = 3,
                Direction = 270,
                Opacity = 0.22
            };

            Grid cardGrid = new Grid();
            cardGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Header
            cardGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Todo list
            cardGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Add input bar
            cardGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Footer status

            // 1. Header (Two-row spacious draggable header: Top drag & toolbar strip + Title row)
            _headerBorder = new Border();
            _headerBorder.CornerRadius = new CornerRadius(11, 11, 0, 0);
            _headerBorder.Padding = new Thickness(10, 6, 8, 7);
            _headerBorder.MouseLeftButtonDown += Header_MouseLeftButtonDown;

            StackPanel headerStack = new StackPanel();

            // Row A: Generous Drag Strip (left/center) + Action Toolbar (right)
            DockPanel topBar = new DockPanel();
            topBar.LastChildFill = true;
            topBar.MinHeight = 28;

            // Right-side toolbar buttons
            StackPanel toolbar = new StackPanel();
            toolbar.Orientation = Orientation.Horizontal;
            toolbar.VerticalAlignment = VerticalAlignment.Center;
            DockPanel.SetDock(toolbar, Dock.Right);

            // Pushpin button (圖釘置頂按鈕)
            _pinButton = new Button();
            _pinButton.Width = 26;
            _pinButton.Height = 26;
            _pinButton.Margin = new Thickness(1, 0, 2, 0);
            _pinButton.Cursor = Cursors.Hand;
            _pinButton.Focusable = false;
            _pinButton.Template = UiHelper.GetPinButtonTemplate();
            _pinButton.Click += delegate { TogglePin(); };
            toolbar.Children.Add(_pinButton);

            // Color button
            _colorButton = UiHelper.CreateHeaderIconButton(
                UiHelper.CreatePaletteIcon(12, _theme.AccentBrush),
                "更換便利貼顏色", 25, 25);
            _colorButton.Margin = new Thickness(1, 0, 1, 0);
            _colorButton.Click += delegate
            {
                if (_colorPopup != null)
                {
                    _colorPopup.IsOpen = !_colorPopup.IsOpen;
                }
            };
            toolbar.Children.Add(_colorButton);

            // Add new sticky note button (+)
            Button addNoteBtn = UiHelper.CreateHeaderIconButton(
                UiHelper.CreatePlusIcon(13, "#444444"),
                "新增一張便利貼", 25, 25);
            addNoteBtn.Margin = new Thickness(1, 0, 1, 0);
            addNoteBtn.Click += delegate { _controller.AddNewNoteNear(this); };
            toolbar.Children.Add(addNoteBtn);

            // Manager / count settings button
            Button managerBtn = UiHelper.CreateHeaderIconButton(
                UiHelper.CreateManagerIcon(13, "#444444"),
                "便利貼總管 / 自訂便利貼張數", 25, 25);
            managerBtn.Margin = new Thickness(1, 0, 1, 0);
            managerBtn.Click += delegate { _controller.ShowManagerWindow(); };
            toolbar.Children.Add(managerBtn);

            // Minimize button (最小化)
            Button minimizeBtn = UiHelper.CreateHeaderIconButton(
                UiHelper.CreateMinimizeIcon(13, "#444444"),
                "最小化此便利貼（可從工作列或右下角系統匣還原）", 25, 25);
            minimizeBtn.Margin = new Thickness(1, 0, 1, 0);
            minimizeBtn.Click += delegate { WindowState = WindowState.Minimized; };
            toolbar.Children.Add(minimizeBtn);

            // Close / Delete note button
            Button deleteNoteBtn = UiHelper.CreateHeaderIconButton(
                UiHelper.CreateCloseIcon(12, "#555555"),
                "刪除此便利貼", 25, 25);
            deleteNoteBtn.Margin = new Thickness(1, 0, 0, 0);
            deleteNoteBtn.Click += delegate { RequestDeleteThisNote(); };
            toolbar.Children.Add(deleteNoteBtn);

            topBar.Children.Add(toolbar);

            // Left/center generous drag area (with subtle grip dots + optional 置頂 badge)
            Border dragZone = new Border();
            dragZone.Background = Brushes.Transparent;
            dragZone.Cursor = Cursors.SizeAll;
            dragZone.ToolTip = "按住拖曳移動便利貼位置";
            dragZone.Margin = new Thickness(0, 0, 6, 0);

            StackPanel dragContent = new StackPanel();
            dragContent.Orientation = Orientation.Horizontal;
            dragContent.VerticalAlignment = VerticalAlignment.Center;

            UIElement gripIcon = UiHelper.CreateDragGripIcon(13, 13, "#66000000");
            FrameworkElement gripFe = gripIcon as FrameworkElement;
            if (gripFe != null)
            {
                gripFe.Margin = new Thickness(0, 0, 6, 0);
                gripFe.VerticalAlignment = VerticalAlignment.Center;
            }
            dragContent.Children.Add(gripIcon);

            _pinnedBadge = new Border();
            _pinnedBadge.Background = NoteTheme.CreateBrush("#D93025");
            _pinnedBadge.CornerRadius = new CornerRadius(4);
            _pinnedBadge.Padding = new Thickness(5, 1, 5, 1);
            _pinnedBadge.Margin = new Thickness(0, 0, 6, 0);
            _pinnedBadge.VerticalAlignment = VerticalAlignment.Center;
            _pinnedBadge.Child = new TextBlock
            {
                Text = "置頂",
                FontSize = 10,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White
            };
            dragContent.Children.Add(_pinnedBadge);

            dragZone.Child = dragContent;
            topBar.Children.Add(dragZone);
            headerStack.Children.Add(topBar);

            // Row B: Title row (click-drag moves the note; double-click edits the title)
            Grid titleHost = new Grid();
            titleHost.Margin = new Thickness(2, 3, 2, 0);

            _titleDisplay = new TextBlock();
            _titleDisplay.Text = string.IsNullOrEmpty(Data.Title) ? "未命名便利貼" : Data.Title;
            _titleDisplay.FontSize = 14.5;
            _titleDisplay.FontWeight = FontWeights.SemiBold;
            _titleDisplay.Foreground = NoteTheme.CreateBrush("#262626");
            _titleDisplay.TextTrimming = TextTrimming.CharacterEllipsis;
            _titleDisplay.VerticalAlignment = VerticalAlignment.Center;
            _titleDisplay.Padding = new Thickness(2, 2, 2, 2);
            _titleDisplay.Cursor = Cursors.SizeAll;
            _titleDisplay.ToolTip = "按住拖曳移動位置；雙擊可編輯標題";

            _titleBox = new TextBox();
            _titleBox.Text = Data.Title;
            _titleBox.FontSize = 14.5;
            _titleBox.FontWeight = FontWeights.SemiBold;
            _titleBox.Foreground = NoteTheme.CreateBrush("#262626");
            _titleBox.Background = Brushes.White;
            _titleBox.BorderBrush = _theme.AccentBrush;
            _titleBox.BorderThickness = new Thickness(1);
            _titleBox.VerticalContentAlignment = VerticalAlignment.Center;
            _titleBox.Padding = new Thickness(4, 1, 4, 1);
            _titleBox.Visibility = Visibility.Collapsed;

            Action commitTitleEdit = delegate
            {
                if (_titleBox.Visibility != Visibility.Visible) return;
                string updated = _titleBox.Text == null ? string.Empty : _titleBox.Text.Trim();
                if (string.IsNullOrEmpty(updated))
                {
                    updated = "便利貼";
                }
                Data.Title = updated;
                Title = updated;
                _titleDisplay.Text = updated;
                _titleBox.Text = updated;
                _titleBox.Visibility = Visibility.Collapsed;
                _titleDisplay.Visibility = Visibility.Visible;
                _controller.NotifyNoteMetadataChanged();
            };

            _titleDisplay.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                if (e.ClickCount == 2)
                {
                    _titleDisplay.Visibility = Visibility.Collapsed;
                    _titleBox.Text = Data.Title;
                    _titleBox.Visibility = Visibility.Visible;
                    _titleBox.Focus();
                    _titleBox.SelectAll();
                    e.Handled = true;
                }
            };

            _titleBox.LostFocus += delegate { commitTitleEdit(); };
            _titleBox.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Enter)
                {
                    commitTitleEdit();
                    e.Handled = true;
                }
                else if (e.Key == Key.Escape)
                {
                    _titleBox.Text = Data.Title;
                    _titleBox.Visibility = Visibility.Collapsed;
                    _titleDisplay.Visibility = Visibility.Visible;
                    e.Handled = true;
                }
            };

            titleHost.Children.Add(_titleDisplay);
            titleHost.Children.Add(_titleBox);
            headerStack.Children.Add(titleHost);

            _headerBorder.Child = headerStack;
            Grid.SetRow(_headerBorder, 0);
            cardGrid.Children.Add(_headerBorder);

            BuildColorPopup();

            // 2. Scrollable Todo Items list (with mouse drag-and-drop reordering)
            _listScrollViewer = new ScrollViewer();
            _listScrollViewer.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            _listScrollViewer.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            _listScrollViewer.Padding = new Thickness(10, 8, 10, 4);

            Grid listContainer = new Grid();
            _itemsPanel = new StackPanel();
            _itemsPanel.Orientation = Orientation.Vertical;
            _itemsPanel.Background = Brushes.Transparent;
            _itemsPanel.PreviewMouseMove += ItemsPanel_PreviewMouseMove;
            _itemsPanel.PreviewMouseLeftButtonUp += ItemsPanel_PreviewMouseLeftButtonUp;
            _itemsPanel.LostMouseCapture += delegate { CancelItemDrag(); };

            _dragOverlayCanvas = new Canvas();
            _dragOverlayCanvas.IsHitTestVisible = false;
            _dragOverlayCanvas.ClipToBounds = false;

            _emptyHint = new TextBlock();
            _emptyHint.Text = "目前沒有待辦事項\n請在下方輸入並按 Enter 新增";
            _emptyHint.TextAlignment = TextAlignment.Center;
            _emptyHint.Foreground = NoteTheme.CreateBrush("#88000000");
            _emptyHint.FontSize = 12.5;
            _emptyHint.Margin = new Thickness(0, 32, 0, 0);
            _emptyHint.IsHitTestVisible = false;

            listContainer.Children.Add(_itemsPanel);
            listContainer.Children.Add(_dragOverlayCanvas);
            listContainer.Children.Add(_emptyHint);
            _listScrollViewer.Content = listContainer;

            PreviewKeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Escape && _isDraggingItem)
                {
                    CancelItemDrag();
                    e.Handled = true;
                }
            };
            PreviewMouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
            {
                if (_dragCandidateItem != null && !_isDraggingItem && !_itemsPanel.IsMouseOver)
                {
                    CancelItemDrag();
                }
            };

            Grid.SetRow(_listScrollViewer, 1);
            cardGrid.Children.Add(_listScrollViewer);

            // 3. Quick Add Item Bar
            Border addBarContainer = new Border();
            addBarContainer.Padding = new Thickness(10, 6, 10, 6);

            _inputBorder = new Border();
            _inputBorder.CornerRadius = new CornerRadius(8);
            _inputBorder.BorderThickness = new Thickness(1);
            _inputBorder.Padding = new Thickness(8, 4, 4, 4);

            DockPanel inputDock = new DockPanel();

            _addItemButton = new Button();
            _addItemButton.Content = "+ 新增";
            _addItemButton.FontSize = 12;
            _addItemButton.FontWeight = FontWeights.SemiBold;
            _addItemButton.Foreground = Brushes.White;
            _addItemButton.Padding = new Thickness(10, 4, 10, 4);
            _addItemButton.Margin = new Thickness(6, 0, 0, 0);
            _addItemButton.Cursor = Cursors.Hand;
            _addItemButton.BorderThickness = new Thickness(0);
            _addItemButton.Template = UiHelper.GetPillButtonTemplate();
            _addItemButton.Click += delegate { AddNewTodoItem(); };
            DockPanel.SetDock(_addItemButton, Dock.Right);
            inputDock.Children.Add(_addItemButton);

            _newItemStarButton = UiHelper.CreateHeaderIconButton(
                UiHelper.CreateStarIcon(false, 14),
                "標記為重要事項（星號）", 24, 24);
            _newItemStarButton.Margin = new Thickness(0, 0, 4, 0);
            _newItemStarButton.Opacity = 0.55;
            _newItemStarButton.Click += delegate
            {
                _newItemImportant = !_newItemImportant;
                UpdateNewItemStarVisual();
                _newItemBox.Focus();
            };
            DockPanel.SetDock(_newItemStarButton, Dock.Left);
            inputDock.Children.Add(_newItemStarButton);

            Grid textOverlay = new Grid();
            _newItemPlaceholder = new TextBlock();
            _newItemPlaceholder.Text = "輸入新事項，按 Enter 新增...";
            _newItemPlaceholder.FontSize = 12.5;
            _newItemPlaceholder.Foreground = NoteTheme.CreateBrush("#7A7A7A");
            _newItemPlaceholder.VerticalAlignment = VerticalAlignment.Center;
            _newItemPlaceholder.Margin = new Thickness(2, 0, 0, 0);
            _newItemPlaceholder.IsHitTestVisible = false;

            _newItemBox = new TextBox();
            _newItemBox.FontSize = 13;
            _newItemBox.Background = Brushes.Transparent;
            _newItemBox.BorderThickness = new Thickness(0);
            _newItemBox.VerticalContentAlignment = VerticalAlignment.Center;
            _newItemBox.Foreground = NoteTheme.CreateBrush("#222222");
            _newItemBox.TextChanged += delegate
            {
                _newItemPlaceholder.Visibility = string.IsNullOrEmpty(_newItemBox.Text)
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            };
            _newItemBox.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Enter)
                {
                    AddNewTodoItem();
                    e.Handled = true;
                }
            };

            textOverlay.Children.Add(_newItemPlaceholder);
            textOverlay.Children.Add(_newItemBox);
            inputDock.Children.Add(textOverlay);

            _inputBorder.Child = inputDock;
            addBarContainer.Child = _inputBorder;
            Grid.SetRow(addBarContainer, 2);
            cardGrid.Children.Add(addBarContainer);

            // 4. Footer status bar + resize corner (footer blank space also draggable)
            Grid footerGrid = new Grid();
            footerGrid.Margin = new Thickness(12, 0, 4, 6);
            footerGrid.Background = Brushes.Transparent;
            footerGrid.MouseLeftButtonDown += Header_MouseLeftButtonDown;

            DockPanel footerDock = new DockPanel();
            footerDock.VerticalAlignment = VerticalAlignment.Center;

            // Resize thumb at bottom right
            Thumb resizeCorner = CreateResizeThumb();
            DockPanel.SetDock(resizeCorner, Dock.Right);
            footerDock.Children.Add(resizeCorner);

            _clearDoneButton = new Button();
            _clearDoneButton.Content = "清除已完成";
            _clearDoneButton.FontSize = 11;
            _clearDoneButton.Foreground = NoteTheme.CreateBrush("#666666");
            _clearDoneButton.Background = Brushes.Transparent;
            _clearDoneButton.BorderThickness = new Thickness(0);
            _clearDoneButton.Padding = new Thickness(6, 2, 6, 2);
            _clearDoneButton.Margin = new Thickness(0, 0, 6, 0);
            _clearDoneButton.Cursor = Cursors.Hand;
            _clearDoneButton.Template = UiHelper.GetIconButtonTemplate();
            _clearDoneButton.Click += delegate { ClearCompletedItems(); };
            DockPanel.SetDock(_clearDoneButton, Dock.Right);
            footerDock.Children.Add(_clearDoneButton);

            _statusText = new TextBlock();
            _statusText.FontSize = 11;
            _statusText.Foreground = NoteTheme.CreateBrush("#77000000");
            _statusText.VerticalAlignment = VerticalAlignment.Center;
            footerDock.Children.Add(_statusText);

            footerGrid.Children.Add(footerDock);
            Grid.SetRow(footerGrid, 3);
            cardGrid.Children.Add(footerGrid);

            _cardBorder.Child = cardGrid;
            rootWrapper.Children.Add(_cardBorder);

            // Invisible right & bottom edge resize thumbs
            Thumb rightEdge = new Thumb
            {
                Width = 5,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 12, 0, 14),
                Cursor = Cursors.SizeWE,
                Opacity = 0
            };
            rightEdge.DragDelta += delegate(object s, DragDeltaEventArgs e)
            {
                double next = Width + e.HorizontalChange;
                if (next >= MinWidth) Width = next;
            };
            rootWrapper.Children.Add(rightEdge);

            Thumb bottomEdge = new Thumb
            {
                Height = 5,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(12, 0, 14, 0),
                Cursor = Cursors.SizeNS,
                Opacity = 0
            };
            bottomEdge.DragDelta += delegate(object s, DragDeltaEventArgs e)
            {
                double next = Height + e.VerticalChange;
                if (next >= MinHeight) Height = next;
            };
            rootWrapper.Children.Add(bottomEdge);

            Content = rootWrapper;
        }

        private Thumb CreateResizeThumb()
        {
            Thumb thumb = new Thumb();
            thumb.Width = 16;
            thumb.Height = 16;
            thumb.Cursor = Cursors.SizeNWSE;
            thumb.ToolTip = "拖曳可調整便利貼大小";

            ControlTemplate tpl = new ControlTemplate(typeof(Thumb));
            FrameworkElementFactory gridFactory = new FrameworkElementFactory(typeof(Grid));
            gridFactory.SetValue(Panel.BackgroundProperty, Brushes.Transparent);

            FrameworkElementFactory pathFactory = new FrameworkElementFactory(typeof(Path));
            pathFactory.SetValue(Path.DataProperty, Geometry.Parse("M 13,5 L 5,13 M 13,9 L 9,13"));
            pathFactory.SetValue(Shape.StrokeProperty, NoteTheme.CreateBrush("#55000000"));
            pathFactory.SetValue(Shape.StrokeThicknessProperty, 1.3);
            pathFactory.SetValue(Shape.StrokeStartLineCapProperty, PenLineCap.Round);
            pathFactory.SetValue(Shape.StrokeEndLineCapProperty, PenLineCap.Round);

            gridFactory.AppendChild(pathFactory);
            tpl.VisualTree = gridFactory;
            thumb.Template = tpl;

            thumb.DragDelta += delegate(object s, DragDeltaEventArgs e)
            {
                double nextW = Width + e.HorizontalChange;
                double nextH = Height + e.VerticalChange;
                if (nextW >= MinWidth) Width = nextW;
                if (nextH >= MinHeight) Height = nextH;
            };
            return thumb;
        }

        private void BuildColorPopup()
        {
            _colorPopup = new Popup();
            _colorPopup.PlacementTarget = _colorButton;
            _colorPopup.Placement = PlacementMode.Bottom;
            _colorPopup.StaysOpen = false;
            _colorPopup.AllowsTransparency = true;

            Border popupBorder = new Border();
            popupBorder.Background = Brushes.White;
            popupBorder.BorderBrush = NoteTheme.CreateBrush("#CCCCCC");
            popupBorder.BorderThickness = new Thickness(1);
            popupBorder.CornerRadius = new CornerRadius(8);
            popupBorder.Padding = new Thickness(6);
            popupBorder.Margin = new Thickness(4);
            popupBorder.Effect = new DropShadowEffect
            {
                BlurRadius = 10,
                ShadowDepth = 2,
                Opacity = 0.2
            };

            StackPanel swatchRow = new StackPanel { Orientation = Orientation.Horizontal };
            for (int i = 0; i < ThemeCatalog.All.Count; i++)
            {
                NoteTheme themeOption = ThemeCatalog.All[i];
                Button swatch = new Button();
                swatch.Width = 24;
                swatch.Height = 24;
                swatch.Margin = new Thickness(3);
                swatch.ToolTip = themeOption.DisplayName;
                swatch.Cursor = Cursors.Hand;
                swatch.Template = UiHelper.GetIconButtonTemplate();

                Ellipse circle = new Ellipse
                {
                    Width = 18,
                    Height = 18,
                    Fill = themeOption.HeaderBrush,
                    Stroke = themeOption.AccentBrush,
                    StrokeThickness = 1.5
                };
                swatch.Content = circle;
                swatch.Click += delegate
                {
                    SetTheme(themeOption.Key);
                    _colorPopup.IsOpen = false;
                };
                swatchRow.Children.Add(swatch);
            }

            popupBorder.Child = swatchRow;
            _colorPopup.Child = popupBorder;
        }

        private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                try
                {
                    DragMove();
                }
                catch
                {
                }
            }
        }

        public void SetTheme(string themeKey)
        {
            Data.ThemeKey = themeKey;
            _theme = ThemeCatalog.GetByKey(themeKey);
            ApplyTheme();
            RefreshItems();
            _controller.NotifyNoteMetadataChanged();
        }

        private void ApplyTheme()
        {
            _cardBorder.Background = _theme.BodyBrush;
            _cardBorder.BorderBrush = _theme.BorderBrush;
            _headerBorder.Background = _theme.HeaderBrush;
            _colorButton.Content = UiHelper.CreatePaletteIcon(12, _theme.AccentBrush);
            _titleBox.BorderBrush = _theme.AccentBrush;
            _inputBorder.Background = _theme.InputBgBrush;
            _inputBorder.BorderBrush = _theme.BorderBrush;
            _addItemButton.Background = _theme.AccentBrush;
        }

        public void TogglePin()
        {
            SetPinned(!Data.IsPinned);
        }

        public void FocusNewItemInput()
        {
            if (WindowState == WindowState.Minimized)
            {
                WindowState = WindowState.Normal;
            }
            if (!Data.IsPinned)
            {
                // Momentarily lift to foreground so Windows reliably brings the new note to the front
                Topmost = true;
                Topmost = false;
            }
            Activate();
            if (_newItemBox != null)
            {
                _newItemBox.Focus();
                Keyboard.Focus(_newItemBox);
            }
        }

        public void SetPinned(bool pinned)
        {
            Data.IsPinned = pinned;
            Topmost = pinned;
            UpdatePinVisual();
            _controller.NotifyNoteMetadataChanged();
        }

        private void UpdatePinVisual()
        {
            bool pinned = Data.IsPinned;
            _pinButton.Content = UiHelper.CreatePushpinIcon(pinned, 16);
            if (pinned)
            {
                _pinButton.Background = NoteTheme.CreateBrush("#26D93025");
                _pinButton.BorderBrush = NoteTheme.CreateBrush("#99D93025");
                _pinButton.BorderThickness = new Thickness(1);
                _pinButton.ToolTip = "目前：已置頂（點擊圖釘取消置頂）";
                _pinnedBadge.Visibility = Visibility.Visible;
            }
            else
            {
                _pinButton.Background = Brushes.Transparent;
                _pinButton.BorderBrush = Brushes.Transparent;
                _pinButton.BorderThickness = new Thickness(1);
                _pinButton.ToolTip = "目前：未置頂（點擊圖釘置頂於最上層）";
                _pinnedBadge.Visibility = Visibility.Collapsed;
            }
        }

        private void UpdateNewItemStarVisual()
        {
            if (_newItemStarButton == null) return;
            _newItemStarButton.Content = UiHelper.CreateStarIcon(_newItemImportant, 14);
            _newItemStarButton.Opacity = _newItemImportant ? 1.0 : 0.55;
            _newItemStarButton.ToolTip = _newItemImportant
                ? "此新事項將標記為重要（點擊取消）"
                : "將此新事項標記為重要（前面加星號）";
        }

        private void AddNewTodoItem()
        {
            string text = _newItemBox.Text == null ? string.Empty : _newItemBox.Text.Trim();
            if (string.IsNullOrEmpty(text))
            {
                _newItemBox.Focus();
                return;
            }

            TodoItemData item = new TodoItemData
            {
                Text = text,
                IsDone = false,
                IsImportant = _newItemImportant
            };
            Data.Items.Add(item);
            _newItemBox.Text = string.Empty;
            if (_newItemImportant)
            {
                _newItemImportant = false;
                UpdateNewItemStarVisual();
            }
            RefreshItems();
            _controller.NotifyNoteMetadataChanged();
            _newItemBox.Focus();
        }

        private void ClearCompletedItems()
        {
            int removed = Data.Items.RemoveAll(delegate(TodoItemData x) { return x.IsDone; });
            if (removed > 0)
            {
                RefreshItems();
                _controller.NotifyNoteMetadataChanged();
            }
        }

        public void RefreshItems()
        {
            CancelItemDrag(false);
            _itemsPanel.Children.Clear();

            int total = Data.Items.Count;
            int doneCount = 0;
            int importantCount = 0;

            for (int i = 0; i < total; i++)
            {
                TodoItemData item = Data.Items[i];
                if (item.IsDone) doneCount++;
                if (item.IsImportant && !item.IsDone) importantCount++;
                _itemsPanel.Children.Add(BuildTodoRow(item));
            }

            _emptyHint.Visibility = total == 0 ? Visibility.Visible : Visibility.Collapsed;

            if (total == 0)
            {
                _statusText.Text = "0 個事項";
            }
            else if (importantCount > 0)
            {
                _statusText.Text = string.Format("共 {0} 項 · ★ {1} 重要 · 已完成 {2}", total, importantCount, doneCount);
            }
            else
            {
                _statusText.Text = string.Format("共 {0} 項 · 已完成 {1} 項", total, doneCount);
            }

            _clearDoneButton.Visibility = doneCount > 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        public bool MoveItemToIndex(int oldIndex, int newIndex)
        {
            if (oldIndex < 0 || oldIndex >= Data.Items.Count) return false;
            if (newIndex < 0) newIndex = 0;
            if (newIndex >= Data.Items.Count) newIndex = Data.Items.Count - 1;
            if (oldIndex == newIndex) return false;

            TodoItemData moving = Data.Items[oldIndex];
            Data.Items.RemoveAt(oldIndex);
            Data.Items.Insert(newIndex, moving);
            return true;
        }

        private static bool IsInsideControl<T>(DependencyObject source) where T : DependencyObject
        {
            DependencyObject cur = source;
            while (cur != null)
            {
                if (cur is T) return true;
                if (cur is Visual || cur is System.Windows.Media.Media3D.Visual3D)
                {
                    cur = VisualTreeHelper.GetParent(cur);
                }
                else
                {
                    cur = LogicalTreeHelper.GetParent(cur);
                }
            }
            return false;
        }

        private double GetChildFullHeight(int index)
        {
            if (index < 0 || index >= _itemsPanel.Children.Count) return 0;
            FrameworkElement fe = _itemsPanel.Children[index] as FrameworkElement;
            if (fe == null) return 0;
            double h = fe.ActualHeight > 0 ? fe.ActualHeight : fe.Height;
            if (double.IsNaN(h) || h <= 0) h = _dragBarHeight;
            return h + fe.Margin.Top + fe.Margin.Bottom;
        }

        private double GetChildLayoutTop(int index)
        {
            double y = 0;
            for (int i = 0; i < index && i < _itemsPanel.Children.Count; i++)
            {
                y += GetChildFullHeight(i);
            }
            return y;
        }

        private FrameworkElement CreateDragPlaceholder(double height)
        {
            Grid slot = new Grid();
            slot.Height = Math.Max(28, height);
            slot.Margin = new Thickness(0, 2, 0, 2);
            slot.IsHitTestVisible = false;

            Color accentColor = _theme.AccentBrush.Color;
            SolidColorBrush softFill = new SolidColorBrush(Color.FromArgb(24, accentColor.R, accentColor.G, accentColor.B));
            softFill.Freeze();

            Rectangle dashedRect = new Rectangle();
            dashedRect.RadiusX = 7;
            dashedRect.RadiusY = 7;
            dashedRect.Fill = softFill;
            dashedRect.Stroke = _theme.AccentBrush;
            dashedRect.StrokeThickness = 1.4;
            dashedRect.StrokeDashArray = new DoubleCollection(new double[] { 4, 3 });
            dashedRect.Opacity = 0.75;

            slot.Children.Add(dashedRect);
            return slot;
        }

        private Border CreateFloatingDragBar(TodoItemData item, double width, double height)
        {
            Border bar = new Border();
            bar.Width = Math.Max(120, width);
            bar.MinHeight = Math.Max(28, height);
            bar.CornerRadius = new CornerRadius(8);
            bar.Padding = new Thickness(4, 5, 20, 5);
            bar.Background = Brushes.White;
            bar.BorderBrush = _theme.AccentBrush;
            bar.BorderThickness = new Thickness(1.6);
            bar.Opacity = 0.96;
            bar.IsHitTestVisible = false;
            bar.RenderTransformOrigin = new Point(0.5, 0.5);
            bar.RenderTransform = new ScaleTransform(1.018, 1.018);
            bar.Effect = new DropShadowEffect
            {
                Color = Colors.Black,
                BlurRadius = 15,
                ShadowDepth = 5,
                Direction = 270,
                Opacity = 0.28
            };

            DockPanel dock = new DockPanel { LastChildFill = true };

            // Left accent stripe to emphasize moving the whole bar
            Border accentBar = new Border
            {
                Width = 3.5,
                CornerRadius = new CornerRadius(2),
                Background = _theme.AccentBrush,
                Margin = new Thickness(0, 1, 6, 1)
            };
            DockPanel.SetDock(accentBar, Dock.Left);
            dock.Children.Add(accentBar);

            // Highlighted drag grip
            UIElement grip = UiHelper.CreateDragGripIcon(11, 13, _theme.AccentHex);
            FrameworkElement gripFe = grip as FrameworkElement;
            if (gripFe != null)
            {
                gripFe.VerticalAlignment = VerticalAlignment.Center;
                gripFe.Margin = new Thickness(0, 0, 5, 0);
            }
            DockPanel.SetDock(grip, Dock.Left);
            dock.Children.Add(grip);

            // Checkbox state mirror
            CheckBox cb = new CheckBox
            {
                IsChecked = item.IsDone,
                Foreground = _theme.AccentBrush,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 2, 5, 0),
                IsHitTestVisible = false,
                Template = UiHelper.GetCheckBoxTemplate()
            };
            DockPanel.SetDock(cb, Dock.Left);
            dock.Children.Add(cb);

            if (item.IsImportant)
            {
                UIElement starIcon = UiHelper.CreateStarIcon(true, 14);
                FrameworkElement starFe = starIcon as FrameworkElement;
                if (starFe != null)
                {
                    starFe.VerticalAlignment = VerticalAlignment.Top;
                    starFe.Margin = new Thickness(0, 4, 5, 0);
                }
                DockPanel.SetDock(starIcon, Dock.Left);
                dock.Children.Add(starIcon);
            }

            // Item text
            TextBlock txt = new TextBlock
            {
                Text = item.Text,
                FontSize = 13.5,
                FontWeight = item.IsImportant && !item.IsDone ? FontWeights.SemiBold : FontWeights.Medium,
                TextWrapping = TextWrapping.Wrap,
                VerticalAlignment = VerticalAlignment.Center,
                Padding = new Thickness(1, 1, 4, 1)
            };
            if (item.IsDone)
            {
                txt.TextDecorations = TextDecorations.Strikethrough;
                txt.Foreground = NoteTheme.CreateBrush("#88000000");
            }
            else
            {
                txt.Foreground = NoteTheme.CreateBrush("#1E1E1E");
            }
            dock.Children.Add(txt);

            bar.Child = dock;
            return bar;
        }

        private void AnimateRowSlide(UIElement row, double fromOffsetY)
        {
            if (row == null) return;
            TranslateTransform tt = new TranslateTransform(0, fromOffsetY);
            row.RenderTransform = tt;

            DoubleAnimation anim = new DoubleAnimation
            {
                From = fromOffsetY,
                To = 0,
                Duration = TimeSpan.FromMilliseconds(130),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            tt.BeginAnimation(TranslateTransform.YProperty, anim);
        }

        private void BeginBarDrag(Point currentPosInPanel)
        {
            _dragOriginalIndex = Data.Items.IndexOf(_dragCandidateItem);
            if (_dragOriginalIndex < 0 || _dragOriginalIndex >= _itemsPanel.Children.Count)
            {
                CancelItemDrag(false);
                return;
            }

            _isDraggingItem = true;
            _currentSlotIndex = _dragOriginalIndex;

            double rowWidth = _dragCandidateRow.ActualWidth > 0 ? _dragCandidateRow.ActualWidth : _itemsPanel.ActualWidth;
            double rowHeight = _dragCandidateRow.ActualHeight > 0 ? _dragCandidateRow.ActualHeight : 32;
            _dragBarHeight = rowHeight;

            double rowTop = GetChildLayoutTop(_dragOriginalIndex);
            _dragGrabOffsetY = _dragStartPoint.Y - rowTop;
            if (_dragGrabOffsetY < 4) _dragGrabOffsetY = 4;
            if (_dragGrabOffsetY > rowHeight - 4) _dragGrabOffsetY = rowHeight - 4;

            // Replace row in panel with dashed parking slot placeholder
            _dragPlaceholder = CreateDragPlaceholder(rowHeight);
            _itemsPanel.Children.RemoveAt(_dragOriginalIndex);
            _itemsPanel.Children.Insert(_dragOriginalIndex, _dragPlaceholder);

            // Create and place floating lifted bar on overlay canvas
            _floatingDragBar = CreateFloatingDragBar(_dragCandidateItem, rowWidth, rowHeight);
            _dragOverlayCanvas.Children.Clear();
            _dragOverlayCanvas.Children.Add(_floatingDragBar);
            Canvas.SetLeft(_floatingDragBar, 0);
            UpdateFloatingBarAndSlots(currentPosInPanel);

            _itemsPanel.Cursor = Cursors.SizeNS;
            _itemsPanel.CaptureMouse();
        }

        private void UpdateFloatingBarAndSlots(Point posInPanel)
        {
            if (_floatingDragBar == null || _dragPlaceholder == null) return;

            double totalHeight = GetChildLayoutTop(_itemsPanel.Children.Count);
            double barTop = posInPanel.Y - _dragGrabOffsetY;
            double minTop = -4;
            double maxTop = Math.Max(minTop, totalHeight - _dragBarHeight + 4);
            if (barTop < minTop) barTop = minTop;
            if (barTop > maxTop) barTop = maxTop;

            Canvas.SetTop(_floatingDragBar, barTop);

            // Use top edge for upward swaps and bottom edge for downward swaps.
            // This guarantees a tall (multi-line) dragged item can always cross
            // a shorter first/last item while preserving an 8px hysteresis deadzone
            // so items of any heights never oscillate.
            double dragTopEdge = barTop;
            double dragBottomEdge = barTop + _dragBarHeight;
            double placeholderFullH = GetChildFullHeight(_currentSlotIndex);

            // Live-swap placeholder upward while dragged bar top edge crosses neighbor above's midpoint
            while (_currentSlotIndex > 0)
            {
                int aboveIdx = _currentSlotIndex - 1;
                double aboveTop = GetChildLayoutTop(aboveIdx);
                double aboveH = GetChildFullHeight(aboveIdx);
                if (dragTopEdge < aboveTop + aboveH * 0.5 - 2.0)
                {
                    UIElement displaced = _itemsPanel.Children[aboveIdx];
                    _itemsPanel.Children.RemoveAt(_currentSlotIndex);
                    _itemsPanel.Children.Insert(aboveIdx, _dragPlaceholder);
                    _currentSlotIndex = aboveIdx;
                    // Neighbor moved down by placeholderFullH -> animate from -placeholderFullH to 0
                    AnimateRowSlide(displaced, -placeholderFullH);
                }
                else
                {
                    break;
                }
            }

            // Live-swap placeholder downward while dragged bar bottom edge crosses neighbor below's midpoint
            while (_currentSlotIndex < _itemsPanel.Children.Count - 1)
            {
                int belowIdx = _currentSlotIndex + 1;
                double belowTop = GetChildLayoutTop(belowIdx);
                double belowH = GetChildFullHeight(belowIdx);
                if (dragBottomEdge > belowTop + belowH * 0.5 + 2.0)
                {
                    UIElement displaced = _itemsPanel.Children[belowIdx];
                    _itemsPanel.Children.RemoveAt(_currentSlotIndex);
                    _itemsPanel.Children.Insert(belowIdx, _dragPlaceholder);
                    _currentSlotIndex = belowIdx;
                    // Neighbor moved up by placeholderFullH -> animate from +placeholderFullH to 0
                    AnimateRowSlide(displaced, placeholderFullH);
                }
                else
                {
                    break;
                }
            }
        }

        private void ItemsPanel_PreviewMouseMove(object sender, MouseEventArgs e)
        {
            if (_dragCandidateItem == null) return;

            if (e.LeftButton != MouseButtonState.Pressed)
            {
                CancelItemDrag(true);
                return;
            }

            Point pos = e.GetPosition(_itemsPanel);

            if (!_isDraggingItem)
            {
                double dx = Math.Abs(pos.X - _dragStartPoint.X);
                double dy = Math.Abs(pos.Y - _dragStartPoint.Y);
                if (dx < 5 && dy < 5) return;

                BeginBarDrag(pos);
                return;
            }

            UpdateFloatingBarAndSlots(pos);
            AutoScrollWhileDragging(e.GetPosition(_listScrollViewer));
        }

        private void AutoScrollWhileDragging(Point posInScrollViewer)
        {
            if (_listScrollViewer == null) return;
            const double edgeMargin = 28.0;
            const double step = 12.0;

            if (posInScrollViewer.Y < edgeMargin && _listScrollViewer.VerticalOffset > 0)
            {
                _listScrollViewer.ScrollToVerticalOffset(Math.Max(0, _listScrollViewer.VerticalOffset - step));
            }
            else if (posInScrollViewer.Y > _listScrollViewer.ViewportHeight - edgeMargin)
            {
                _listScrollViewer.ScrollToVerticalOffset(_listScrollViewer.VerticalOffset + step);
            }
        }

        private void ItemsPanel_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (_dragCandidateItem == null) return;

            Action clickEdit = _dragClickEditAction;
            bool wasDragging = _isDraggingItem;
            int origIdx = _dragOriginalIndex;
            int finalSlot = _currentSlotIndex;

            CancelItemDrag(false);

            if (wasDragging)
            {
                bool changed = MoveItemToIndex(origIdx, finalSlot);
                RefreshItems();
                if (changed)
                {
                    _controller.NotifyNoteMetadataChanged();
                }
                e.Handled = true;
            }
            else if (clickEdit != null)
            {
                clickEdit();
                e.Handled = true;
            }
        }

        private void CancelItemDrag()
        {
            CancelItemDrag(true);
        }

        private void CancelItemDrag(bool rebuildIfWasDragging)
        {
            bool wasDragging = _isDraggingItem;

            _dragCandidateItem = null;
            _dragCandidateRow = null;
            _dragClickEditAction = null;
            _isDraggingItem = false;
            _dragOriginalIndex = -1;
            _currentSlotIndex = -1;
            _floatingDragBar = null;
            _dragPlaceholder = null;

            if (_dragOverlayCanvas != null)
            {
                _dragOverlayCanvas.Children.Clear();
            }
            if (_itemsPanel != null && _itemsPanel.IsMouseCaptured)
            {
                _itemsPanel.ReleaseMouseCapture();
            }
            if (_itemsPanel != null)
            {
                _itemsPanel.Cursor = null;
            }

            if (wasDragging && rebuildIfWasDragging)
            {
                RefreshItems();
            }
        }

        private UIElement BuildTodoRow(TodoItemData item)
        {
            Border rowBorder = new Border();
            rowBorder.CornerRadius = new CornerRadius(7);
            rowBorder.Padding = new Thickness(4, 5, 4, 5);
            rowBorder.Margin = new Thickness(0, 2, 0, 2);
            rowBorder.Background = Brushes.Transparent;
            rowBorder.BorderBrush = Brushes.Transparent;
            rowBorder.BorderThickness = new Thickness(1);

            DockPanel rowDock = new DockPanel();
            rowDock.LastChildFill = true;

            // Hover delete button on right (no up/down arrows; drag directly to reorder)
            Button delBtn = UiHelper.CreateHeaderIconButton(
                UiHelper.CreateCloseIcon(11, "#B03030"), "刪除此事項", 22, 22);
            delBtn.VerticalAlignment = VerticalAlignment.Center;
            delBtn.Visibility = Visibility.Hidden;
            delBtn.Click += delegate
            {
                Data.Items.Remove(item);
                RefreshItems();
                _controller.NotifyNoteMetadataChanged();
            };
            DockPanel.SetDock(delBtn, Dock.Right);
            rowDock.Children.Add(delBtn);

            // Subtle drag handle on far left
            Border dragGripWrap = new Border();
            dragGripWrap.Background = Brushes.Transparent;
            dragGripWrap.VerticalAlignment = VerticalAlignment.Top;
            dragGripWrap.Margin = new Thickness(0, 4, 4, 0);
            dragGripWrap.Cursor = Cursors.SizeNS;
            dragGripWrap.ToolTip = "按住上下拖曳可調整順序";
            dragGripWrap.Opacity = 0.32;
            dragGripWrap.Child = UiHelper.CreateDragGripIcon(11, 13, "#444444");
            DockPanel.SetDock(dragGripWrap, Dock.Left);
            rowDock.Children.Add(dragGripWrap);

            // Checkbox
            CheckBox cb = new CheckBox();
            cb.IsChecked = item.IsDone;
            cb.Foreground = _theme.AccentBrush;
            cb.VerticalAlignment = VerticalAlignment.Top;
            cb.Margin = new Thickness(0, 2, 3, 0);
            cb.Cursor = Cursors.Hand;
            cb.Template = UiHelper.GetCheckBoxTemplate();
            cb.Click += delegate
            {
                item.IsDone = cb.IsChecked == true;
                RefreshItems();
                _controller.NotifyNoteMetadataChanged();
            };
            DockPanel.SetDock(cb, Dock.Left);
            rowDock.Children.Add(cb);

            // Important star toggle button (★ / ☆) right in front of item text
            Button starBtn = UiHelper.CreateHeaderIconButton(
                UiHelper.CreateStarIcon(item.IsImportant, 14),
                item.IsImportant ? "重要事項（點擊取消星號）" : "標記為重要事項（星號）",
                20, 20);
            starBtn.VerticalAlignment = VerticalAlignment.Top;
            starBtn.Margin = new Thickness(0, 2, 5, 0);
            starBtn.Opacity = item.IsImportant ? 1.0 : 0.25;
            starBtn.Click += delegate
            {
                item.IsImportant = !item.IsImportant;
                RefreshItems();
                _controller.NotifyNoteMetadataChanged();
            };
            DockPanel.SetDock(starBtn, Dock.Left);
            rowDock.Children.Add(starBtn);

            // Inline editable text (click to edit; click-and-drag to reorder)
            Grid textHost = new Grid();

            TextBlock displayBlock = new TextBlock();
            displayBlock.Text = item.Text;
            displayBlock.FontSize = 13.5;
            displayBlock.TextWrapping = TextWrapping.Wrap;
            displayBlock.VerticalAlignment = VerticalAlignment.Center;
            displayBlock.Cursor = Cursors.Hand;
            displayBlock.Padding = new Thickness(1, 1, 4, 1);
            displayBlock.ToolTip = "點擊可修改內容；按住上下拖曳可調整順序";
            if (item.IsDone)
            {
                displayBlock.TextDecorations = TextDecorations.Strikethrough;
                displayBlock.Foreground = NoteTheme.CreateBrush("#88000000");
            }
            else if (item.IsImportant)
            {
                displayBlock.FontWeight = FontWeights.SemiBold;
                displayBlock.Foreground = NoteTheme.CreateBrush("#1F1F1F");
            }
            else
            {
                displayBlock.Foreground = NoteTheme.CreateBrush("#262626");
            }

            TextBox editBox = new TextBox();
            editBox.Text = item.Text;
            editBox.FontSize = 13.5;
            editBox.TextWrapping = TextWrapping.Wrap;
            editBox.Background = Brushes.White;
            editBox.BorderBrush = _theme.AccentBrush;
            editBox.BorderThickness = new Thickness(1);
            editBox.Padding = new Thickness(3, 1, 3, 1);
            editBox.Visibility = Visibility.Collapsed;

            Action enterEdit = delegate
            {
                displayBlock.Visibility = Visibility.Collapsed;
                editBox.Text = item.Text;
                editBox.Visibility = Visibility.Visible;
                editBox.Focus();
                editBox.CaretIndex = editBox.Text.Length;
            };

            Action commitEdit = delegate
            {
                if (editBox.Visibility != Visibility.Visible) return;
                string updated = editBox.Text == null ? string.Empty : editBox.Text.Trim();
                editBox.Visibility = Visibility.Collapsed;
                displayBlock.Visibility = Visibility.Visible;

                if (string.IsNullOrEmpty(updated))
                {
                    Data.Items.Remove(item);
                    RefreshItems();
                    _controller.NotifyNoteMetadataChanged();
                }
                else if (updated != item.Text)
                {
                    item.Text = updated;
                    displayBlock.Text = updated;
                    _controller.NotifyNoteMetadataChanged();
                }
            };

            editBox.LostFocus += delegate { commitEdit(); };
            editBox.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Enter)
                {
                    commitEdit();
                    e.Handled = true;
                }
                else if (e.Key == Key.Escape)
                {
                    editBox.Text = item.Text;
                    editBox.Visibility = Visibility.Collapsed;
                    displayBlock.Visibility = Visibility.Visible;
                    e.Handled = true;
                }
            };

            textHost.Children.Add(displayBlock);
            textHost.Children.Add(editBox);
            rowDock.Children.Add(textHost);

            rowBorder.Child = rowDock;

            // Start drag candidate on row mouse down (except CheckBox, Button, or active TextBox)
            rowBorder.PreviewMouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                if (editBox.Visibility == Visibility.Visible) return;
                DependencyObject src = e.OriginalSource as DependencyObject;
                if (IsInsideControl<CheckBox>(src) || IsInsideControl<Button>(src) || IsInsideControl<TextBox>(src))
                {
                    return;
                }

                _dragCandidateItem = item;
                _dragCandidateRow = rowBorder;
                _dragStartPoint = e.GetPosition(_itemsPanel);
                _dragClickEditAction = IsInsideControl<TextBlock>(src) ? enterEdit : null;
                _isDraggingItem = false;
                _dragOriginalIndex = -1;
                _currentSlotIndex = -1;
            };

            rowBorder.MouseEnter += delegate
            {
                if (!_isDraggingItem)
                {
                    rowBorder.Background = _theme.ItemHoverBrush;
                    delBtn.Visibility = Visibility.Visible;
                    dragGripWrap.Opacity = 0.85;
                    if (!item.IsImportant) starBtn.Opacity = 0.85;
                }
            };
            rowBorder.MouseLeave += delegate
            {
                if (!_isDraggingItem)
                {
                    rowBorder.Background = Brushes.Transparent;
                    delBtn.Visibility = Visibility.Hidden;
                    dragGripWrap.Opacity = 0.32;
                    if (!item.IsImportant) starBtn.Opacity = 0.25;
                }
            };

            return rowBorder;
        }

        private void RequestDeleteThisNote()
        {
            if (_controller.NoteCount <= 1)
            {
                MessageBoxResult r = MessageBox.Show(
                    this,
                    "這是最後一張便利貼。確定要關閉整個便利貼程式嗎？\n（選「否」將保留此便利貼；您隨時可從右下角系統匣重新開啟）",
                    "刪除便利貼",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);
                if (r == MessageBoxResult.Yes)
                {
                    _controller.ExitApplication();
                }
                return;
            }

            if (Data.Items.Count > 0)
            {
                MessageBoxResult r = MessageBox.Show(
                    this,
                    string.Format("「{0}」內還有 {1} 個事項，確定要刪除這張便利貼嗎？", Data.Title, Data.Items.Count),
                    "確認刪除",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);
                if (r != MessageBoxResult.Yes) return;
            }

            _controller.RemoveNote(this);
        }
    }
}
