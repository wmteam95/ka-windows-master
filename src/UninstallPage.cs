using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace KA
{
    public class UninstallPage
    {
        private List<Prog> _all = new List<Prog>();
        private readonly Dictionary<Prog, CheckBox> _checks = new Dictionary<Prog, CheckBox>();
        private readonly ContentControl _host = new ContentControl();
        private string _filter = "junk";
        private string _query = "";
        private bool _loaded;
        private List<Leftover> _left = new List<Leftover>();
        private List<Prog> _removed = new List<Prog>();
        private TextBlock _count;
        private StackPanel _list;
        private Button _go;

        public UIElement Build()
        {
            if (_loaded) { ShowList(); }
            else
            {
                _host.Content = T.Text("Dasturlar ro'yxati yuklanmoqda...", 15, false, T.Muted);
                _ = Load();
            }
            return Pages.Frame("Dasturlarni o'chirish", "Dastur ham, uning qoldiqlari ham o'chiriladi", _host);
        }

        private async Task Load()
        {
            var a = await Task.Run(() => Uninstaller.ListWin32());
            var b = await Uninstaller.ListAppx();
            _all = a.Concat(b).OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase).ToList();
            _loaded = true;
            ShowList();
        }

        private static string Size(Prog p)
        {
            if (p.SizeKB <= 0) return "";
            double mb = p.SizeKB / 1024.0;
            return mb >= 1024 ? (mb / 1024.0).ToString("0.0") + " GB" : mb.ToString("0") + " MB";
        }

        private void ShowList()
        {
            var search = new TextBox { Width = 280, Height = 38, FontSize = 14, Text = _query, VerticalContentAlignment = VerticalAlignment.Center, Padding = new Thickness(8, 0, 8, 0), Margin = new Thickness(0, 0, 12, 0) };
            search.TextChanged += (o, e) => { _query = search.Text; FillRows(); };
            var chips = T.HStack(search);
            foreach (var f in new[] { new[] { "all", "Hammasi" }, new[] { "junk", "Keraksizlar (tavsiya)" }, new[] { "Win32", "Win32" }, new[] { "Appx", "Appx" } })
            {
                string key = f[0];
                var b = T.Btn(f[1], () => { _filter = key; ShowList(); }, _filter == key, 34);
                chips.Children.Add(b);
            }
            _list = new StackPanel();
            var sv = new ScrollViewer { Content = T.Card(_list), VerticalScrollBarVisibility = ScrollBarVisibility.Auto };

            _count = T.Text("", 14);
            _count.Margin = new Thickness(0, 0, 14, 0);
            _go = T.Btn("Butunlay o'chirish", () => _ = Start(), true);
            var bar = new DockPanel { LastChildFill = false };
            DockPanel.SetDock(_count, Dock.Left);
            bar.Children.Add(_count);
            DockPanel.SetDock(_go, Dock.Right);
            _go.Margin = new Thickness(0);
            bar.Children.Add(_go);
            var barCard = T.Card(bar, 14);
            barCard.Margin = new Thickness(0, 14, 0, 0);

            var g = new Grid();
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            chips.Margin = new Thickness(0, 0, 0, 12);
            g.Children.Add(chips);
            Grid.SetRow(sv, 1);
            g.Children.Add(sv);
            Grid.SetRow(barCard, 2);
            g.Children.Add(barCard);
            _host.Content = g;
            FillRows();
        }

        private void FillRows()
        {
            if (_list == null) return;
            var keep = new HashSet<Prog>(_checks.Where(k => k.Value.IsChecked == true).Select(k => k.Key));
            _list.Children.Clear();
            _checks.Clear();
            IEnumerable<Prog> q = _all;
            if (_filter == "junk") q = q.Where(x => x.Junk);
            else if (_filter == "Win32" || _filter == "Appx") q = q.Where(x => x.Kind == _filter);
            if (!string.IsNullOrWhiteSpace(_query)) q = q.Where(x => x.Name.IndexOf(_query, StringComparison.OrdinalIgnoreCase) >= 0 || (x.Publisher ?? "").IndexOf(_query, StringComparison.OrdinalIgnoreCase) >= 0);
            var rows = q.ToList();
            if (rows.Count == 0) _list.Children.Add(new TextBlock { Text = _filter == "junk" ? "Tavsiya etilgan keraksiz dastur topilmadi. \"Hammasi\" ni tanlang." : "Hech narsa topilmadi.", Margin = new Thickness(18), Foreground = T.Muted });
            foreach (var p in rows)
            {
                var row = new DockPanel { Height = 50, Margin = new Thickness(18, 0, 18, 0) };
                var cb = new CheckBox { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 14, 0), IsChecked = keep.Contains(p) };
                cb.LayoutTransform = new System.Windows.Media.ScaleTransform(1.2, 1.2);
                cb.Checked += (o, e) => Recount();
                cb.Unchecked += (o, e) => Recount();
                _checks[p] = cb;
                DockPanel.SetDock(cb, Dock.Left);
                row.Children.Add(cb);
                var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                var sz = T.Text(Size(p), 13, false, T.Muted);
                sz.Width = 70; sz.TextAlignment = TextAlignment.Right;
                right.Children.Add(sz);
                right.Children.Add(T.Badge(p.Kind, p.Kind == "Appx" ? "ok" : "nt"));
                if (p.SystemLike) right.Children.Add(T.Badge("Tizim", "wr"));
                DockPanel.SetDock(right, Dock.Right);
                row.Children.Add(right);
                var pub = T.Text(p.Publisher ?? "", 13, false, T.Muted);
                pub.Width = 170; pub.TextTrimming = TextTrimming.CharacterEllipsis; pub.TextWrapping = TextWrapping.NoWrap;
                DockPanel.SetDock(pub, Dock.Right);
                row.Children.Add(pub);
                var nm = T.Text(p.Name, 14);
                nm.TextTrimming = TextTrimming.CharacterEllipsis; nm.TextWrapping = TextWrapping.NoWrap;
                nm.MouseLeftButtonUp += (o, e) => cb.IsChecked = cb.IsChecked != true;
                row.Children.Add(nm);
                _list.Children.Add(row);
                _list.Children.Add(T.Divider());
            }
            Recount();
        }

        private void Recount()
        {
            if (_count == null) return;
            var sel = _checks.Where(k => k.Value.IsChecked == true).Select(k => k.Key).ToList();
            long kb = sel.Sum(x => x.SizeKB);
            _count.Text = sel.Count + " ta tanlandi" + (kb > 0 ? " · taxminan " + (kb / 1024) + " MB bo'shaydi" : "");
            if (_go != null) _go.IsEnabled = sel.Count > 0;
        }

        private async Task Start()
        {
            var sel = _checks.Where(k => k.Value.IsChecked == true).Select(k => k.Key).ToList();
            if (sel.Count == 0) return;
            string names = string.Join("\n", sel.Take(12).Select(x => "• " + x.Name)) + (sel.Count > 12 ? "\n..." : "");
            string extra = sel.Any(x => x.SystemLike) ? "\n\nDIQQAT: tanlanganlar orasida tizim uchun muhim bo'lishi mumkin bo'lgan dasturlar bor (drayver, runtime)." : "";
            var r = MessageBox.Show("Quyidagi dasturlar o'chiriladi:\n\n" + names + extra + "\n\nDavom etamizmi?", "KA Windows Master", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (r != MessageBoxResult.Yes) return;

            var status = T.Text("Boshlanmoqda...", 15);
            _host.Content = status;
            if (!Session.RestorePointDone)
            {
                status.Text = "Tiklash nuqtasi yaratilmoqda...";
                var rp = await Ps.RunEmbedded("Settings.ps1", "-Action restorepoint");
                foreach (var l in rp)
                {
                    var p = l.Split('|');
                    if (p.Length >= 3) Session.Add("Tiklash nuqtasi", p[2], p[1] == "OK" ? "OK" : "ERR");
                    if (p.Length >= 2 && p[1] == "OK") Session.RestorePointDone = true;
                }
            }
            _removed = new List<Prog>();
            foreach (var p in sel)
            {
                int code = await Uninstaller.RunUninstall(p, s => status.Text = s);
                _removed.Add(p);
                Session.Add("Dastur o'chirish", p.Name + (code == 0 ? "" : " (chiqish kodi " + code + ")"), code == 0 ? "OK" : "ERR");
            }
            status.Text = "Qoldiqlar qidirilmoqda...";
            var remaining = await Task.Run(() => Uninstaller.ListWin32());
            _left = await Task.Run(() =>
            {
                var res = new List<Leftover>();
                foreach (var p in _removed) res.AddRange(Uninstaller.Scan(p, remaining));
                return res;
            });
            ShowLeftovers();
        }

        private void ShowLeftovers()
        {
            var checks = new List<(Leftover, CheckBox)>();
            var list = new StackPanel();
            if (_left.Count == 0) list.Children.Add(new TextBlock { Text = "Qoldiq topilmadi. Dastur toza o'chirildi.", Margin = new Thickness(18), Foreground = T.Muted });
            foreach (var grp in _left.GroupBy(x => x.Kind))
            {
                var head = new DockPanel { Height = 40, Background = T.Bg };
                head.Children.Add(new TextBlock { Text = grp.Key == "Papka" ? "Papkalar" : grp.Key == "Reyestr" ? "Reyestr kalitlari" : "Xizmatlar", FontWeight = FontWeights.SemiBold, Margin = new Thickness(18, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center });
                list.Children.Add(head);
                foreach (var l in grp)
                {
                    var row = new DockPanel { MinHeight = 44, Margin = new Thickness(18, 4, 18, 4) };
                    var cb = new CheckBox { IsChecked = l.Selected, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) };
                    DockPanel.SetDock(cb, Dock.Left);
                    row.Children.Add(cb);
                    if (!l.Strong)
                    {
                        var b = T.Badge("Shubhali", "wr");
                        DockPanel.SetDock(b, Dock.Right);
                        row.Children.Add(b);
                    }
                    var t = T.Text(l.Path, 13);
                    t.FontFamily = new System.Windows.Media.FontFamily("Consolas");
                    row.Children.Add(t);
                    list.Children.Add(row);
                    list.Children.Add(T.Divider());
                    checks.Add((l, cb));
                }
            }
            var info = T.Text("Tanlanganlar o'chirishdan oldin reyestr zaxirasi (.reg) saqlanadi. \"Shubhali\" belgilanganlar standart bo'yicha tanlanmagan.", 13, false, T.Muted);
            var del = T.Btn("Tanlanganlarni o'chirish", null, true);
            var skip = T.Btn("Qoldiqlarni o'tkazib yuborish", () => ShowResult(0, 0, 0, 0), false);
            del.Click += (o, e) =>
            {
                string backup = Path.Combine(Session.ReportDir, "registry_backup");
                int folders = 0, keys = 0, svc = 0, fail = 0, n = 0;
                foreach (var (l, cb) in checks)
                {
                    if (cb.IsChecked != true) continue;
                    string res = Uninstaller.Delete(l, backup, ++n);
                    if (res == "OK" || res == "yo'q edi")
                    {
                        if (l.Kind == "Papka") folders++; else if (l.Kind == "Reyestr") keys++; else svc++;
                        Session.Add("Qoldiq tozalash", l.Kind + ": " + l.Path, "OK");
                    }
                    else { fail++; Session.Add("Qoldiq tozalash", l.Kind + ": " + l.Path + " (" + res + ")", "ERR"); }
                }
                ShowResult(folders, keys, svc, fail);
            };
            var bar = new DockPanel { LastChildFill = true };
            var btns = T.HStack(skip, del);
            DockPanel.SetDock(btns, Dock.Right);
            bar.Children.Add(btns);
            bar.Children.Add(info);
            var barCard = T.Card(bar, 14);
            barCard.Margin = new Thickness(0, 14, 0, 0);
            var g = new Grid();
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var title = T.Text(_removed.Count + " ta dastur o'chirildi. Topilgan qoldiqlar:", 15, true);
            title.Margin = new Thickness(0, 0, 0, 10);
            var inner = new Grid();
            inner.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            inner.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            inner.Children.Add(title);
            var sv = new ScrollViewer { Content = T.Card(list), VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            Grid.SetRow(sv, 1);
            inner.Children.Add(sv);
            g.Children.Add(inner);
            Grid.SetRow(barCard, 1);
            g.Children.Add(barCard);
            _host.Content = g;
        }

        private void ShowResult(int folders, int keys, int svc, int fail)
        {
            var wrap = new WrapPanel();
            foreach (var t in new[] { new[] { _removed.Count.ToString(), "dastur o'chirildi" }, new[] { folders.ToString(), "papka o'chirildi" }, new[] { keys.ToString(), "reyestr kaliti" }, new[] { svc.ToString(), "xizmat" } })
            {
                var sp = new StackPanel();
                sp.Children.Add(T.Text(t[0], 28, true));
                sp.Children.Add(T.Text(t[1], 14, false, T.Muted));
                var c = T.Card(sp, 18);
                c.Width = 200; c.Margin = new Thickness(0, 0, 14, 14);
                wrap.Children.Add(c);
            }
            var sp2 = new StackPanel();
            sp2.Children.Add(wrap);
            if (fail > 0) sp2.Children.Add(T.Text(fail + " ta element o'chmadi (band bo'lishi mumkin). Hisobotda ko'rishingiz mumkin.", 14, false, T.Muted));
            sp2.Children.Add(T.Text("Reyestr zaxirasi: " + Path.Combine(Session.ReportDir, "registry_backup"), 13, false, T.Muted));
            var btns = T.HStack(T.Btn("Hisobotni ochish", () => Pages.Win.Navigate("rep")), T.Btn("Yana dasturlarni o'chirish", () => { _loaded = false; _checks.Clear(); _host.Content = T.Text("Yuklanmoqda...", 15, false, T.Muted); _ = Load(); }, true));
            btns.Margin = new Thickness(0, 14, 0, 0);
            sp2.Children.Add(btns);
            _host.Content = sp2;
        }
    }
}
