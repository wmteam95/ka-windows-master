using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;

namespace KA
{
    public static class T
    {
        public static SolidColorBrush B(string hex)
        {
            var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            b.Freeze();
            return b;
        }

        public static readonly Brush Side = B("#12304F");
        public static readonly Brush SideHover = B("#1D4670");
        public static readonly Brush Bg = B("#F3F5F9");
        public static readonly Brush Ink = B("#1C2430");
        public static readonly Brush Muted = B("#4A5565");
        public static readonly Brush Line = B("#DFE4EA");
        public static readonly Brush Blue = B("#1769D1");
        public static readonly Brush White = B("#FFFFFF");
        public static readonly Brush Gold = B("#F2B134");
        public static readonly Brush SideText = B("#D6E4F3");

        private static Style _btn;

        public static Style BtnStyle
        {
            get
            {
                if (_btn == null)
                {
                    string xaml = @"<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
<Style x:Key='Btn' TargetType='Button'>
<Setter Property='Cursor' Value='Hand'/>
<Setter Property='Template'><Setter.Value>
<ControlTemplate TargetType='Button'>
<Border x:Name='bd' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}' CornerRadius='8' Padding='{TemplateBinding Padding}'>
<ContentPresenter HorizontalAlignment='{TemplateBinding HorizontalContentAlignment}' VerticalAlignment='Center'/>
</Border>
<ControlTemplate.Triggers>
<Trigger Property='IsMouseOver' Value='True'><Setter TargetName='bd' Property='Opacity' Value='0.85'/></Trigger>
<Trigger Property='IsEnabled' Value='False'><Setter TargetName='bd' Property='Opacity' Value='0.45'/></Trigger>
</ControlTemplate.Triggers>
</ControlTemplate>
</Setter.Value></Setter>
</Style>
</ResourceDictionary>";
                    var rd = (ResourceDictionary)XamlReader.Parse(xaml);
                    _btn = (Style)rd["Btn"];
                }
                return _btn;
            }
        }

        public static TextBlock Text(string s, double size = 14, bool bold = false, Brush fg = null)
        {
            return new TextBlock
            {
                Text = s,
                FontSize = size,
                FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
                Foreground = fg ?? Ink,
                TextWrapping = TextWrapping.Wrap,
                VerticalAlignment = VerticalAlignment.Center
            };
        }

        public static Button Btn(string s, Action click, bool primary = false, double h = 40)
        {
            var b = new Button
            {
                Style = BtnStyle,
                Content = s,
                Height = h,
                Padding = new Thickness(h < 36 ? 12 : 18, 0, h < 36 ? 12 : 18, 0),
                FontSize = h < 36 ? 13 : 14,
                FontWeight = FontWeights.SemiBold,
                Background = primary ? Blue : White,
                Foreground = primary ? White : Ink,
                BorderBrush = primary ? Blue : B("#C5CCD8"),
                BorderThickness = new Thickness(1),
                HorizontalContentAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 10, 0)
            };
            if (click != null) b.Click += (o, e) => click();
            return b;
        }

        public static Border Card(UIElement child, double pad = 0)
        {
            return new Border
            {
                Background = White,
                BorderBrush = Line,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(pad),
                Child = child
            };
        }

        public static Border Badge(string s, string kind)
        {
            string bg = "#E8ECF2", fg = "#3B4656";
            if (kind == "ok") { bg = "#DCF3E5"; fg = "#0F5C33"; }
            else if (kind == "wr") { bg = "#FDECC8"; fg = "#7A4D00"; }
            else if (kind == "er") { bg = "#FBDCD9"; fg = "#8F1D16"; }
            return new Border
            {
                Background = B(bg),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(10, 4, 10, 4),
                Margin = new Thickness(6, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock { Text = s, FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = B(fg) }
            };
        }

        public static string KindOf(string st)
        {
            switch (st) { case "OK": return "ok"; case "WARN": return "wr"; case "ERR": return "er"; default: return "nt"; }
        }

        public static string LabelOf(string st)
        {
            switch (st) { case "OK": return "OK"; case "WARN": return "DIQQAT"; case "ERR": return "XATO"; default: return "MA'LUMOT"; }
        }

        public static StackPanel VStack(params UIElement[] c)
        {
            var p = new StackPanel { Orientation = Orientation.Vertical };
            foreach (var x in c) p.Children.Add(x);
            return p;
        }

        public static StackPanel HStack(params UIElement[] c)
        {
            var p = new StackPanel { Orientation = Orientation.Horizontal };
            foreach (var x in c) p.Children.Add(x);
            return p;
        }

        public static Border Divider()
        {
            return new Border { Height = 1, Background = B("#EEF0F4") };
        }
    }
}
