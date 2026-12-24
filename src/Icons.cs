using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Shapes;

namespace WindowsStickyNotes
{
    public static class UiHelper
    {
        public static readonly FontFamily DefaultFont = new FontFamily("Microsoft JhengHei UI, Segoe UI");

        private static ControlTemplate _iconButtonTemplate;
        private static ControlTemplate _pillButtonTemplate;
        private static ControlTemplate _checkboxTemplate;

        public static ControlTemplate GetIconButtonTemplate()
        {
            if (_iconButtonTemplate == null)
            {
                string xaml =
                    "<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' " +
                    "                 xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Button'>" +
                    "  <Border x:Name='Bd' Background='{TemplateBinding Background}' " +
                    "          BorderBrush='{TemplateBinding BorderBrush}' " +
                    "          BorderThickness='{TemplateBinding BorderThickness}' " +
                    "          CornerRadius='6' Padding='{TemplateBinding Padding}' SnapsToDevicePixels='True'>" +
                    "    <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>" +
                    "  </Border>" +
                    "  <ControlTemplate.Triggers>" +
                    "    <Trigger Property='IsMouseOver' Value='True'>" +
                    "      <Setter TargetName='Bd' Property='Background' Value='#1F000000'/>" +
                    "    </Trigger>" +
                    "    <Trigger Property='IsPressed' Value='True'>" +
                    "      <Setter TargetName='Bd' Property='Background' Value='#33000000'/>" +
                    "    </Trigger>" +
                    "    <Trigger Property='IsEnabled' Value='False'>" +
                    "      <Setter TargetName='Bd' Property='Opacity' Value='0.35'/>" +
                    "    </Trigger>" +
                    "  </ControlTemplate.Triggers>" +
                    "</ControlTemplate>";
                _iconButtonTemplate = (ControlTemplate)XamlReader.Parse(xaml);
            }
            return _iconButtonTemplate;
        }

        public static ControlTemplate GetPinButtonTemplate()
        {
            string xaml =
                "<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' " +
                "                 xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Button'>" +
                "  <Border x:Name='Bd' Background='{TemplateBinding Background}' " +
                "          BorderBrush='{TemplateBinding BorderBrush}' " +
                "          BorderThickness='{TemplateBinding BorderThickness}' " +
                "          CornerRadius='6' Padding='{TemplateBinding Padding}' SnapsToDevicePixels='True'>" +
                "    <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>" +
                "  </Border>" +
                "  <ControlTemplate.Triggers>" +
                "    <Trigger Property='IsMouseOver' Value='True'>" +
                "      <Setter TargetName='Bd' Property='Opacity' Value='0.88'/>" +
                "    </Trigger>" +
                "    <Trigger Property='IsPressed' Value='True'>" +
                "      <Setter TargetName='Bd' Property='Opacity' Value='0.72'/>" +
                "    </Trigger>" +
                "  </ControlTemplate.Triggers>" +
                "</ControlTemplate>";
            return (ControlTemplate)XamlReader.Parse(xaml);
        }

        public static ControlTemplate GetPillButtonTemplate()
        {
            if (_pillButtonTemplate == null)
            {
                string xaml =
                    "<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' " +
                    "                 xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Button'>" +
                    "  <Border x:Name='Bd' Background='{TemplateBinding Background}' " +
                    "          BorderBrush='{TemplateBinding BorderBrush}' " +
                    "          BorderThickness='{TemplateBinding BorderThickness}' " +
                    "          CornerRadius='6' Padding='{TemplateBinding Padding}' SnapsToDevicePixels='True'>" +
                    "    <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>" +
                    "  </Border>" +
                    "  <ControlTemplate.Triggers>" +
                    "    <Trigger Property='IsMouseOver' Value='True'>" +
                    "      <Setter TargetName='Bd' Property='Opacity' Value='0.88'/>" +
                    "    </Trigger>" +
                    "    <Trigger Property='IsPressed' Value='True'>" +
                    "      <Setter TargetName='Bd' Property='Opacity' Value='0.75'/>" +
                    "    </Trigger>" +
                    "    <Trigger Property='IsEnabled' Value='False'>" +
                    "      <Setter TargetName='Bd' Property='Opacity' Value='0.4'/>" +
                    "    </Trigger>" +
                    "  </ControlTemplate.Triggers>" +
                    "</ControlTemplate>";
                _pillButtonTemplate = (ControlTemplate)XamlReader.Parse(xaml);
            }
            return _pillButtonTemplate;
        }

        public static ControlTemplate GetCheckBoxTemplate()
        {
            if (_checkboxTemplate == null)
            {
                string xaml =
                    "<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' " +
                    "                 xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='CheckBox'>" +
                    "  <Grid Background='Transparent' Width='20' Height='20'>" +
                    "    <Border x:Name='Box' Width='16' Height='16' CornerRadius='4' " +
                    "            Background='#FFFFFFFF' BorderBrush='#FF8E8E8E' BorderThickness='1.5' " +
                    "            HorizontalAlignment='Center' VerticalAlignment='Center'>" +
                    "      <Path x:Name='CheckMark' Data='M 2.5,6.5 L 5.5,9.5 L 10.5,3.5' " +
                    "            Stroke='#FFFFFFFF' StrokeThickness='2' StrokeStartLineCap='Round' " +
                    "            StrokeEndLineCap='Round' StrokeLineJoin='Round' Visibility='Collapsed'/>" +
                    "    </Border>" +
                    "  </Grid>" +
                    "  <ControlTemplate.Triggers>" +
                    "    <Trigger Property='IsMouseOver' Value='True'>" +
                    "      <Setter TargetName='Box' Property='BorderBrush' Value='#FF333333'/>" +
                    "    </Trigger>" +
                    "    <Trigger Property='IsChecked' Value='True'>" +
                    "      <Setter TargetName='Box' Property='Background' Value='{Binding Foreground, RelativeSource={RelativeSource TemplatedParent}}'/>" +
                    "      <Setter TargetName='Box' Property='BorderBrush' Value='{Binding Foreground, RelativeSource={RelativeSource TemplatedParent}}'/>" +
                    "      <Setter TargetName='CheckMark' Property='Visibility' Value='Visible'/>" +
                    "    </Trigger>" +
                    "  </ControlTemplate.Triggers>" +
                    "</ControlTemplate>";
                _checkboxTemplate = (ControlTemplate)XamlReader.Parse(xaml);
            }
            return _checkboxTemplate;
        }

        public static Button CreateHeaderIconButton(UIElement icon, string tooltip, double width, double height)
        {
            Button btn = new Button();
            btn.Content = icon;
            btn.ToolTip = tooltip;
            btn.Width = width;
            btn.Height = height;
            btn.Padding = new Thickness(0);
            btn.Background = Brushes.Transparent;
            btn.BorderBrush = Brushes.Transparent;
            btn.BorderThickness = new Thickness(0);
            btn.Cursor = Cursors.Hand;
            btn.Focusable = false;
            btn.Template = GetIconButtonTemplate();
            return btn;
        }

        /// <summary>
        /// Draws a crisp vector pushpin (圖釘) icon.
        /// Pinned: upright, solid crimson red. Unpinned: tilted 40 deg, crisp outline.
        /// </summary>
        public static UIElement CreatePushpinIcon(bool isPinned, double size)
        {
            Canvas canvas = new Canvas();
            canvas.Width = 24;
            canvas.Height = 24;

            // Classic pushpin silhouette: head, neck, flange/collar, sharp needle
            Geometry pinGeometry = Geometry.Parse(
                "M 8,3 L 16,3 C 16.55,3 17,3.45 17,4 L 17,5.4 C 17,5.95 16.55,6.4 16,6.4 " +
                "L 14.9,6.4 L 15.5,11.8 L 18.2,13.6 C 18.7,13.95 19,14.5 19,15.1 L 19,15.8 " +
                "L 13,15.8 L 13,21.4 L 12,23 L 11,21.4 L 11,15.8 " +
                "L 5,15.8 L 5,15.1 C 5,14.5 5.3,13.95 5.8,13.6 L 8.5,11.8 L 9.1,6.4 " +
                "L 8,6.4 C 7.45,6.4 7,5.95 7,5.4 L 7,4 C 7,3.45 7.45,3 8,3 Z");

            Path pinPath = new Path();
            pinPath.Data = pinGeometry;
            pinPath.StrokeLineJoin = PenLineJoin.Round;

            if (isPinned)
            {
                pinPath.Fill = NoteTheme.CreateBrush("#D93025");
                pinPath.Stroke = NoteTheme.CreateBrush("#A51D15");
                pinPath.StrokeThickness = 1.1;
            }
            else
            {
                pinPath.Fill = NoteTheme.CreateBrush("#22000000");
                pinPath.Stroke = NoteTheme.CreateBrush("#555555");
                pinPath.StrokeThickness = 1.5;
                pinPath.RenderTransform = new RotateTransform(42, 12, 12);
            }

            canvas.Children.Add(pinPath);

            Viewbox vb = new Viewbox();
            vb.Width = size;
            vb.Height = size;
            vb.Stretch = Stretch.Uniform;
            vb.Child = canvas;
            return vb;
        }

        public static UIElement CreatePlusIcon(double size, string strokeHex)
        {
            Canvas c = new Canvas { Width = 24, Height = 24 };
            Path p = new Path();
            p.Data = Geometry.Parse("M 12,5 L 12,19 M 5,12 L 19,12");
            p.Stroke = NoteTheme.CreateBrush(strokeHex);
            p.StrokeThickness = 2.2;
            p.StrokeStartLineCap = PenLineCap.Round;
            p.StrokeEndLineCap = PenLineCap.Round;
            c.Children.Add(p);

            return new Viewbox { Width = size, Height = size, Child = c };
        }

        public static UIElement CreateCloseIcon(double size, string strokeHex)
        {
            Canvas c = new Canvas { Width = 24, Height = 24 };
            Path p = new Path();
            p.Data = Geometry.Parse("M 6.5,6.5 L 17.5,17.5 M 17.5,6.5 L 6.5,17.5");
            p.Stroke = NoteTheme.CreateBrush(strokeHex);
            p.StrokeThickness = 2.1;
            p.StrokeStartLineCap = PenLineCap.Round;
            p.StrokeEndLineCap = PenLineCap.Round;
            c.Children.Add(p);

            return new Viewbox { Width = size, Height = size, Child = c };
        }

        public static UIElement CreateMinimizeIcon(double size, string strokeHex)
        {
            Canvas c = new Canvas { Width = 24, Height = 24 };
            Path p = new Path();
            p.Data = Geometry.Parse("M 5.5,13.5 L 18.5,13.5");
            p.Stroke = NoteTheme.CreateBrush(strokeHex);
            p.StrokeThickness = 2.2;
            p.StrokeStartLineCap = PenLineCap.Round;
            p.StrokeEndLineCap = PenLineCap.Round;
            c.Children.Add(p);

            return new Viewbox { Width = size, Height = size, Child = c };
        }

        public static UIElement CreateDragGripIcon(double width, double height, string fillHex)
        {
            Canvas c = new Canvas { Width = 16, Height = 16 };
            SolidColorBrush brush = NoteTheme.CreateBrush(fillHex);
            double[] xs = new double[] { 4, 10 };
            double[] ys = new double[] { 2.5, 7, 11.5 };
            for (int r = 0; r < ys.Length; r++)
            {
                for (int col = 0; col < xs.Length; col++)
                {
                    Ellipse dot = new Ellipse { Width = 2.5, Height = 2.5, Fill = brush };
                    Canvas.SetLeft(dot, xs[col]);
                    Canvas.SetTop(dot, ys[r]);
                    c.Children.Add(dot);
                }
            }
            return new Viewbox { Width = width, Height = height, Child = c };
        }

        public static UIElement CreatePaletteIcon(double size, SolidColorBrush dotBrush)
        {
            Grid g = new Grid { Width = size, Height = size };
            Ellipse outer = new Ellipse
            {
                Width = size,
                Height = size,
                Fill = dotBrush,
                Stroke = NoteTheme.CreateBrush("#66000000"),
                StrokeThickness = 1.2
            };
            g.Children.Add(outer);
            return g;
        }

        public static UIElement CreateManagerIcon(double size, string strokeHex)
        {
            Canvas c = new Canvas { Width = 24, Height = 24 };
            Path p = new Path();
            p.Data = Geometry.Parse("M 4,6.5 L 20,6.5 M 4,12 L 20,12 M 4,17.5 L 20,17.5");
            p.Stroke = NoteTheme.CreateBrush(strokeHex);
            p.StrokeThickness = 2.1;
            p.StrokeStartLineCap = PenLineCap.Round;
            p.StrokeEndLineCap = PenLineCap.Round;
            c.Children.Add(p);

            return new Viewbox { Width = size, Height = size, Child = c };
        }

        public static UIElement CreateArrowIcon(bool up, double size, string strokeHex)
        {
            Canvas c = new Canvas { Width = 24, Height = 24 };
            Path p = new Path();
            p.Data = Geometry.Parse(up ? "M 6,15 L 12,9 L 18,15" : "M 6,9 L 12,15 L 18,9");
            p.Stroke = NoteTheme.CreateBrush(strokeHex);
            p.StrokeThickness = 2.2;
            p.StrokeStartLineCap = PenLineCap.Round;
            p.StrokeEndLineCap = PenLineCap.Round;
            p.StrokeLineJoin = PenLineJoin.Round;
            c.Children.Add(p);

            return new Viewbox { Width = size, Height = size, Child = c };
        }

        /// <summary>
        /// Draws a crisp 5-point star icon (星號) for marking important todo items.
        /// Important: solid warm gold star. Normal: subtle outline star.
        /// </summary>
        public static UIElement CreateStarIcon(bool isImportant, double size)
        {
            Canvas c = new Canvas { Width = 24, Height = 24 };
            Path p = new Path();
            p.Data = Geometry.Parse(
                "M 12,2.4 L 14.9,8.3 L 21.4,9.2 L 16.7,13.8 L 17.8,20.3 " +
                "L 12,17.2 L 6.2,20.3 L 7.3,13.8 L 2.6,9.2 L 9.1,8.3 Z");
            p.StrokeLineJoin = PenLineJoin.Round;

            if (isImportant)
            {
                p.Fill = NoteTheme.CreateBrush("#F59E0B");
                p.Stroke = NoteTheme.CreateBrush("#D97706");
                p.StrokeThickness = 1.4;
            }
            else
            {
                p.Fill = Brushes.Transparent;
                p.Stroke = NoteTheme.CreateBrush("#7A7A7A");
                p.StrokeThickness = 1.7;
            }

            c.Children.Add(p);
            return new Viewbox { Width = size, Height = size, Stretch = Stretch.Uniform, Child = c };
        }
    }
}
