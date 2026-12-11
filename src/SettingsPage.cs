using System.Windows;
using System.Windows.Controls;

namespace KA
{
    public class SItem
    {
        public int Id;
        public string Group;
        public string Name;
        public bool Danger;
        public bool NoUndo;
        public string Warn;
    }

    public static class Catalog
    {
        public static readonly string[][] Groups =
        {
            new[] { "explorer", "Explorer va fayllar" },
            new[] { "taskbar", "Pastki panel" },
            new[] { "lang", "Til va vaqt" },
            new[] { "bloat", "Keraksiz dasturlar" },
            new[] { "system", "Tizim va xavfsizlik" }
        };

        public static readonly List<SItem> Items = new List<SItem>
        {
            new SItem { Id = 1, Group = "explorer", Name = "Fayl kengaytmalarini ko'rsatish" },
            new SItem { Id = 2, Group = "explorer", Name = "Explorer \"Bu kompyuter\" da ochilsin" },
            new SItem { Id = 3, Group = "explorer", Name = "Klassik kontekst menyu (Windows 11)" },
            new SItem { Id = 6, Group = "explorer", Name = "Ish stolida: Bu kompyuter va Foydalanuvchi papkasi" },
            new SItem { Id = 15, Group = "explorer", Name = "Uzun fayl yo'llari (Long Paths)" },
            new SItem { Id = 4, Group = "taskbar", Name = "Qidiruv, Task View, Widgets, Chat, Copilot o'chirilsin" },
            new SItem { Id = 5, Group = "taskbar", Name = "Taskbar dagi qadalgan yorliqlarni tozalash", NoUndo = true },
            new SItem { Id = 7, Group = "lang", Name = "Vaqt zonasi: Toshkent (UTC+5)", NoUndo = true },
            new SItem { Id = 8, Group = "lang", Name = "Klaviatura: EN, RU, UZ (lotin)", NoUndo = true },
            new SItem { Id = 9, Group = "bloat", Name = "O'yinlar va Xbox ilovalarini o'chirish", NoUndo = true },
            new SItem { Id = 10, Group = "bloat", Name = "OneDrive ni o'chirish", NoUndo = true, Warn = "OneDrive o'chiriladi. Agar mijoz fayllari OneDrive papkasida bo'lsa, avval ularni ko'chirib oling. Davom etamizmi?" },
            new SItem { Id = 11, Group = "bloat", Name = "Keraksiz Microsoft ilovalarini o'chirish", NoUndo = true },
            new SItem { Id = 12, Group = "bloat", Name = "Start va qulf ekranidagi reklamalar" },
            new SItem { Id = 13, Group = "bloat", Name = "Edge birinchi ishga tushish oynalari" },
            new SItem { Id = 14, Group = "system", Name = "Sticky Keys oynasini o'chirish" },
            new SItem { Id = 16, Group = "system", Name = "UAC: dastur o'rnatganda so'ramasin", Warn = "UAC o'chirilsa, dasturlar (zararlilari ham) so'rovsiz administrator huquqini oladi. Davom etamizmi?" },
            new SItem { Id = 17, Group = "system", Name = "Windows Update ni o'chirish", Danger = true, Warn = "Windows Update o'chirilsa, xavfsizlik yamoqlari ham kelmaydi. Mijozga aytilganmi? Davom etamizmi?" },
            new SItem { Id = 18, Group = "system", Name = "Windows Update ni qayta yoqish", Danger = true, NoUndo = true },
            new SItem { Id = 19, Group = "system", Name = "Fast Startup va Hibernate ni o'chirish", Danger = true }
        };

        public static Dictionary<int, string> State = new Dictionary<int, string>();
        public static bool Loaded;

        public static async Task Refresh()
        {
            var lines = await Ps.RunEmbedded("Settings.ps1", "-Action list");
            var d = new Dictionary<int, string>();
            foreach (var l in lines)
            {
                var p = l.Split('|');
                int id;
                if (p.Length >= 2 && int.TryParse(p[0], out id)) d[id] = p[1];
            }
            if (d.Count > 0) { State = d; Loaded = true; }
        }

        public static string Get(int id)
        {
            string s;
            return State.TryGetValue(id, out s) ? s : "?";
        }

        public static int AppliedCount(string group)
        {
            return Items.Count(i => i.Group == group && Get(i.Id) == "1");
        }
    }

    public class SettingsPage
    {
        private readonly string _group;
        private readonly string _title;
        private readonly Dictionary<int, CheckBox> _checks = new Dictionary<int, CheckBox>();
        private StackPanel _rows;
        private TextBlock _status;
        private CheckBox _rp;
        private Panel _bar;
        private bool _busy;

        public SettingsPage(string group, string title)
        {
            _group = group;
            _title = title;
        }

        public UIElement Build()
        {
            _rows = new StackPanel();
            var card = T.Card(_rows);
            _status = T.Text("", 13, false, T.Muted);
            _status.Margin = new Thickness(0, 10, 0, 0);

            _rp = new CheckBox { Content = "Tiklash nuqtasi yaratilsin", IsChecked = true, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 14, 0) };
            var bar = new DockPanel { LastChildFill = false };
            var left = T.HStack(T.Btn("Hammasini tanlash", SelectAll, false, 32), T.Btn("Tanlovni tozalash", ClearAll, false, 32));
            DockPanel.SetDock(left, Dock.Left);
            var right = T.HStack(_rp, T.Btn("Qo'llash", Apply, true));
            DockPanel.SetDock(right, Dock.Right);
            bar.Children.Add(left);
            bar.Children.Add(right);
            _bar = bar;
            var barCard = T.Card(bar, 14);

            var grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var sv = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = card };
            grid.Children.Add(sv);
            Grid.SetRow(_status, 1);
            grid.Children.Add(_status);
            Grid.SetRow(barCard, 2);
            barCard.Margin = new Thickness(0, 8, 0, 0);
            grid.Children.Add(barCard);

            Fill();
            if (!Catalog.Loaded) _ = Reload();
            return Pages.Frame(_title, null, grid);
        }

        private async Task Reload()
        {
            _status.Text = "Holat tekshirilmoqda...";
            await Catalog.Refresh();
            _status.Text = "";
            Fill();
        }

        private void Fill()
        {
            _rows.Children.Clear();
            _checks.Clear();
            bool first = true;
            foreach (var it in Catalog.Items.Where(i => i.Group == _group))
            {
                string st = Catalog.Get(it.Id);
                if (st == "NA") continue;
                if (!first) _rows.Children.Add(T.Divider());
                first = false;
                var row = new DockPanel { Height = 54, Margin = new Thickness(18, 0, 18, 0), LastChildFill = true };
                var cb = new CheckBox { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 14, 0), IsEnabled = st != "1" };
                cb.LayoutTransform = new System.Windows.Media.ScaleTransform(1.25, 1.25);
                _checks[it.Id] = cb;
                DockPanel.SetDock(cb, Dock.Left);
                row.Children.Add(cb);

                var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                if (st == "1")
                {
                    right.Children.Add(T.Badge("Qo'llangan", "ok"));
                    if (!it.NoUndo)
                    {
                        var undo = T.Btn("Qaytarish", null, false, 30);
                        undo.Margin = new Thickness(10, 0, 0, 0);
                        int id = it.Id;
                        undo.Click += async (o, e) => await Run("undo", new List<int> { id });
                        right.Children.Add(undo);
                    }
                }
                if (it.Danger) right.Children.Add(T.Badge("Xavfli", "wr"));
                if (it.NoUndo && st != "1") right.Children.Add(T.Badge("Qaytarib bo'lmaydi", "nt"));
                DockPanel.SetDock(right, Dock.Right);
                row.Children.Add(right);

                var label = T.Text(it.Name, 15);
                label.MouseLeftButtonUp += (o, e) => { if (cb.IsEnabled) cb.IsChecked = cb.IsChecked != true; };
                row.Children.Add(label);
                _rows.Children.Add(row);
            }
        }

        private void SelectAll()
        {
            foreach (var it in Catalog.Items.Where(i => i.Group == _group && !i.Danger))
            {
                CheckBox cb;
                if (_checks.TryGetValue(it.Id, out cb) && cb.IsEnabled) cb.IsChecked = true;
            }
        }

        private void ClearAll()
        {
            foreach (var cb in _checks.Values) cb.IsChecked = false;
        }

        private async void Apply()
        {
            var picked = _checks.Where(k => k.Value.IsChecked == true && k.Value.IsEnabled).Select(k => k.Key).OrderBy(x => x).ToList();
            if (picked.Count == 0) { _status.Text = "Hech narsa tanlanmadi"; return; }
            if (picked.Contains(17) && picked.Contains(18)) { MessageBox.Show("Windows Update ni bir vaqtda o'chirib va yoqib bo'lmaydi.", "KA Windows Master"); return; }
            var confirmed = new List<int>();
            foreach (var id in picked)
            {
                var it = Catalog.Items.First(i => i.Id == id);
                if (!string.IsNullOrEmpty(it.Warn))
                {
                    var r = MessageBox.Show(it.Name + "\n\n" + it.Warn, "Ogohlantirish", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                    if (r != MessageBoxResult.Yes) continue;
                }
                confirmed.Add(id);
            }
            if (confirmed.Count == 0) return;
            await Run("apply", confirmed);
        }

        private async Task Run(string action, List<int> ids)
        {
            if (_busy) return;
            _busy = true;
            _bar.IsEnabled = false;
            try
            {
                if (action == "apply" && _rp.IsChecked == true && !Session.RestorePointDone)
                {
                    _status.Text = "Tiklash nuqtasi yaratilmoqda...";
                    var rp = await Ps.RunEmbedded("Settings.ps1", "-Action restorepoint");
                    foreach (var l in rp)
                    {
                        var p = l.Split('|');
                        if (p.Length >= 3) Session.Add("Tiklash nuqtasi", p[2], p[1] == "OK" ? "OK" : "ERR");
                        if (p.Length >= 2 && p[1] == "OK") Session.RestorePointDone = true;
                    }
                }
                _status.Text = action == "apply" ? "Qo'llanmoqda..." : "Qaytarilmoqda...";
                var res = await Ps.RunEmbedded("Settings.ps1", "-Action " + action + " -Ids " + string.Join(",", ids));
                int ok = 0, bad = 0;
                foreach (var l in res)
                {
                    var p = l.Split('|', 3);
                    int id;
                    if (p.Length < 2 || !int.TryParse(p[0], out id)) continue;
                    var it = Catalog.Items.FirstOrDefault(i => i.Id == id);
                    string name = it != null ? it.Name : ("#" + id);
                    string msg = p.Length > 2 ? p[2] : "";
                    if (p[1] == "OK") ok++; else bad++;
                    Session.Add("Sozlama", (action == "undo" ? "Qaytarildi: " : "") + name + (msg != "" ? " - " + msg : ""), p[1]);
                }
                await Catalog.Refresh();
                Fill();
                _status.Text = bad == 0 ? ("Tayyor: " + ok + " ta") : ("Tayyor: " + ok + ", xato yoki o'tkazildi: " + bad);
            }
            finally
            {
                _bar.IsEnabled = true;
                _busy = false;
            }
        }
    }
}
