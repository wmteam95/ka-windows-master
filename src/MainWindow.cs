using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace KA
{
    public class MainWindow : Window
    {
        private readonly ContentControl _content = new ContentControl();
        private readonly Dictionary<string, Button> _nav = new Dictionary<string, Button>();
        private readonly Dictionary<string, UIElement> _cache = new Dictionary<string, UIElement>();
        private string _current;
        private UninstallPage _un = new UninstallPage();

        public static readonly string[] Keys = { "main", "hw", "s_explorer", "s_taskbar", "s_lang", "s_bloat", "s_system", "un", "rep", "lk" };

        public MainWindow()
        {
            Pages.Win = this;
            Title = "KA Windows Master";
            Width = 1100;
            Height = 740;
            MinWidth = 960;
            MinHeight = 640;
            FontFamily = new FontFamily("Segoe UI");
            FontSize = 14;
            Background = T.Bg;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(248) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var side = BuildSide();
            grid.Children.Add(side);
            Grid.SetColumn(_content, 1);
            _content.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            _content.VerticalContentAlignment = VerticalAlignment.Stretch;
            grid.Children.Add(_content);
            Content = grid;
            Navigate("main");
        }

        private UIElement BuildSide()
        {
            var sp = new StackPanel { Margin = new Thickness(14, 20, 14, 14) };
            var logo = new DockPanel { Margin = new Thickness(8, 0, 0, 18) };
            var badge = new Border { Width = 42, Height = 42, CornerRadius = new CornerRadius(10), Background = T.Gold, Margin = new Thickness(0, 0, 12, 0), Child = new TextBlock { Text = "KA", FontSize = 18, FontWeight = FontWeights.Bold, Foreground = T.Side, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
            DockPanel.SetDock(badge, Dock.Left);
            logo.Children.Add(badge);
            var names = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            names.Children.Add(new TextBlock { Text = "Windows Master", FontWeight = FontWeights.Bold, FontSize = 15, Foreground = Brushes.White });
            names.Children.Add(new TextBlock { Text = "Kompyuter Akademiyasi", FontSize = 12, Foreground = T.B("#B9D3EE") });
            logo.Children.Add(names);
            sp.Children.Add(logo);

            sp.Children.Add(Soon("Zaxira nusxa"));
            sp.Children.Add(Nav("main", "Bosh sahifa", false));
            sp.Children.Add(Nav("hw", "Uskuna va drayverlar", false));
            sp.Children.Add(Soon("Dasturlarni o'rnatish"));
            var set = new TextBlock { Text = "Sozlamalar", Foreground = T.SideText, FontSize = 14, Margin = new Thickness(12, 12, 0, 4) };
            sp.Children.Add(set);
            sp.Children.Add(Nav("s_explorer", "Explorer va fayllar", true));
            sp.Children.Add(Nav("s_taskbar", "Pastki panel", true));
            sp.Children.Add(Nav("s_lang", "Til va vaqt", true));
            sp.Children.Add(Nav("s_bloat", "Keraksiz dasturlar", true));
            sp.Children.Add(Nav("s_system", "Tizim va xavfsizlik", true));
            sp.Children.Add(Nav("un", "Dasturlarni o'chirish", false));
            sp.Children.Add(Nav("rep", "Hisobot", false));
            sp.Children.Add(Nav("lk", "Havolalar", false));
            var side = new Border { Background = T.Side, Child = new ScrollViewer { Content = sp, VerticalScrollBarVisibility = ScrollBarVisibility.Auto } };
            return side;
        }

        private UIElement Soon(string text)
        {
            var d = new DockPanel { Height = 42, Margin = new Thickness(12, 0, 8, 0) };
            var pill = new Border { Background = T.B("#2A5280"), CornerRadius = new CornerRadius(10), Padding = new Thickness(7, 2, 7, 2), VerticalAlignment = VerticalAlignment.Center, Child = new TextBlock { Text = "tez orada", FontSize = 11, Foreground = T.SideText } };
            DockPanel.SetDock(pill, Dock.Right);
            d.Children.Add(pill);
            d.Children.Add(new TextBlock { Text = text, Foreground = T.B("#9DB6CF"), VerticalAlignment = VerticalAlignment.Center });
            return d;
        }

        private UIElement Nav(string key, string text, bool sub)
        {
            var b = new Button
            {
                Style = T.BtnStyle,
                Content = text,
                Height = sub ? 36 : 42,
                Margin = new Thickness(sub ? 20 : 0, 2, 0, 2),
                Padding = new Thickness(sub ? 14 : 12, 0, 8, 0),
                HorizontalContentAlignment = HorizontalAlignment.Left,
                Background = Brushes.Transparent,
                Foreground = T.SideText,
                BorderThickness = new Thickness(0),
                FontSize = sub ? 13 : 14
            };
            b.Click += (o, e) => Navigate(key);
            _nav[key] = b;
            return b;
        }

        public void Navigate(string key)
        {
            _current = key;
            foreach (var kv in _nav)
            {
                bool on = kv.Key == key;
                kv.Value.Background = on ? Brushes.White : Brushes.Transparent;
                kv.Value.Foreground = on ? T.Side : T.SideText;
                kv.Value.FontWeight = on ? FontWeights.SemiBold : FontWeights.Normal;
            }
            UIElement page;
            switch (key)
            {
                case "main": page = Pages.Home(); break;
                case "hw":
                    if (!_cache.TryGetValue(key, out page)) { page = new HardwarePage().Build(); _cache[key] = page; }
                    break;
                case "s_explorer": page = new SettingsPage("explorer", "Explorer va fayllar").Build(); break;
                case "s_taskbar": page = new SettingsPage("taskbar", "Pastki panel").Build(); break;
                case "s_lang": page = new SettingsPage("lang", "Til va vaqt").Build(); break;
                case "s_bloat": page = new SettingsPage("bloat", "Keraksiz dasturlar").Build(); break;
                case "s_system": page = new SettingsPage("system", "Tizim va xavfsizlik").Build(); break;
                case "un":
                    if (!_cache.TryGetValue(key, out page)) { page = _un.Build(); _cache[key] = page; }
                    break;
                case "rep": page = Pages.Report(); break;
                default: page = Pages.Links(); break;
            }
            _content.Content = page;
        }

        public async Task SelfTest(string outDir)
        {
            Directory.CreateDirectory(outDir);
            foreach (var k in Keys)
            {
                Navigate(k);
                await Task.Delay(k == "un" ? 9000 : 3500);
                UpdateLayout();
                var root = (FrameworkElement)Content;
                int w = (int)Math.Max(1, ActualWidth), h = (int)Math.Max(1, ActualHeight);
                root.Measure(new Size(w, h));
                root.Arrange(new Rect(0, 0, w, h));
                var rtb = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
                rtb.Render(root);
                var enc = new PngBitmapEncoder();
                enc.Frames.Add(BitmapFrame.Create(rtb));
                using (var fs = File.Create(Path.Combine(outDir, k + ".png"))) enc.Save(fs);
            }
        }
    }

    public static class Program
    {
        [STAThread]
        public static int Main(string[] args)
        {
            var app = new Application();
            app.ShutdownMode = ShutdownMode.OnMainWindowClose;
            string selfOut = (args.Length > 1 && args[0] == "--selftest") ? args[1] : null;
            app.DispatcherUnhandledException += (o, e) =>
            {
                if (selfOut != null)
                {
                    File.WriteAllText(Path.Combine(selfOut, "ERROR.txt"), e.Exception.ToString());
                    Environment.Exit(1);
                }
                MessageBox.Show(e.Exception.Message, "KA Windows Master xatosi");
                e.Handled = true;
            };
            MainWindow w;
            try { w = new MainWindow(); }
            catch (Exception ex)
            {
                if (selfOut != null) { Directory.CreateDirectory(selfOut); File.WriteAllText(Path.Combine(selfOut, "ERROR.txt"), ex.ToString()); return 1; }
                MessageBox.Show(ex.ToString(), "KA Windows Master xatosi");
                return 1;
            }
            if (selfOut != null)
            {
                Directory.CreateDirectory(selfOut);
                w.Loaded += async (o, e) =>
                {
                    try { await w.SelfTest(selfOut); }
                    catch (Exception ex) { File.WriteAllText(Path.Combine(selfOut, "ERROR.txt"), ex.ToString()); }
                    app.Shutdown();
                };
            }
            return app.Run(w);
        }
    }
}
