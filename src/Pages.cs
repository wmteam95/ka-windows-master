using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;

namespace KA
{
    public static class Pages
    {
        public static MainWindow Win;

        public static UIElement Frame(string title, string sub, UIElement body)
        {
            var g = new Grid { Margin = new Thickness(32, 26, 32, 26) };
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            var head = new StackPanel { Margin = new Thickness(0, 0, 0, 18) };
            head.Children.Add(T.Text(title, 24, true));
            if (!string.IsNullOrEmpty(sub))
            {
                var s = T.Text(sub, 14, false, T.Muted);
                s.Margin = new Thickness(0, 4, 0, 0);
                head.Children.Add(s);
            }
            g.Children.Add(head);
            Grid.SetRow(body, 1);
            g.Children.Add(body);
            return g;
        }

        public static UIElement Tile(string title, string text, string badge, string kind, Action click)
        {
            var sp = new StackPanel();
            sp.Children.Add(T.Text(title, 15, true));
            var t = T.Text(text, 14, false, T.Muted);
            t.Margin = new Thickness(0, 6, 0, 10);
            sp.Children.Add(t);
            var bd = T.Badge(badge, kind);
            bd.Margin = new Thickness(0);
            bd.HorizontalAlignment = HorizontalAlignment.Left;
            sp.Children.Add(bd);
            var card = T.Card(sp, 18);
            card.Margin = new Thickness(0, 0, 14, 14);
            card.Cursor = System.Windows.Input.Cursors.Hand;
            if (click != null) card.MouseLeftButtonUp += (o, e) => click();
            return card;
        }

        public static string OsName()
        {
            string prod = "Windows";
            string build = "";
            try
            {
                prod = Convert.ToString(Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion", "ProductName", "Windows"));
                build = Convert.ToString(Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion", "CurrentBuildNumber", ""));
                int b;
                if (int.TryParse(build, out b) && b >= 22000) prod = prod.Replace("Windows 10", "Windows 11");
            }
            catch { }
            return prod + " (build " + build + ")";
        }

        public static UIElement Home()
        {
            var info = new DockPanel();
            var go = T.Btn("Uskunani tekshirish", () => Win.Navigate("hw"), true);
            DockPanel.SetDock(go, Dock.Right);
            info.Children.Add(go);
            var t = new StackPanel();
            t.Children.Add(T.Text(Environment.MachineName, 17, true));
            t.Children.Add(T.Text(OsName() + " · Administrator rejimi", 14, false, T.Muted));
            info.Children.Add(t);

            var wrap = new WrapPanel { Margin = new Thickness(0, 14, 0, 0) };
            foreach (var g in new[] { "uskuna", "sozlama", "ochirish" })
            {
                if (g == "uskuna") wrap.Children.Add(Tile("Uskuna va drayverlar", "Qurilmalar, batareya, disk, drayverlar", "Tekshirish", "nt", () => Win.Navigate("hw")));
                if (g == "sozlama") wrap.Children.Add(Tile("Sozlamalar", "19 ta sozlama, 5 bo'limda", "Ochish", "nt", () => Win.Navigate("s_explorer")));
                if (g == "ochirish") wrap.Children.Add(Tile("Dasturlarni o'chirish", "Keraksiz dasturlarni qoldig'i bilan tozalash", "Ochish", "nt", () => Win.Navigate("un")));
            }
            foreach (var c in wrap.Children) ((FrameworkElement)c).Width = 300;

            var log = new StackPanel();
            if (Session.Log.Count == 0) log.Children.Add(new TextBlock { Text = "Hozircha amallar yo'q", Margin = new Thickness(18, 16, 18, 16), Foreground = T.Muted });
            foreach (var it in Session.Log.AsEnumerable().Reverse().Take(6))
            {
                var row = new DockPanel { Height = 46, Margin = new Thickness(18, 0, 18, 0) };
                var b = T.Badge(it.Status == "OK" ? "Tayyor" : "Diqqat", it.Status == "OK" ? "ok" : "wr");
                DockPanel.SetDock(b, Dock.Right);
                row.Children.Add(b);
                row.Children.Add(T.Text(it.Text, 14));
                log.Children.Add(row);
                log.Children.Add(T.Divider());
            }
            var sp = new StackPanel();
            sp.Children.Add(T.Card(info, 18));
            sp.Children.Add(wrap);
            var h = T.Text("Oxirgi amallar", 15, true);
            h.Margin = new Thickness(0, 6, 0, 8);
            sp.Children.Add(h);
            sp.Children.Add(T.Card(log));
            return Frame("Bosh sahifa", "Mijoz kompyuterini sozlash uchun bo'limni tanlang", new ScrollViewer { Content = sp, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        }

        public static UIElement Links()
        {
            var grid = new WrapPanel();
            foreach (var l in new[]
            {
                new[] { "Telegram kanal", "Yangiliklar va darslar", "https://t.me/Kompyuter_Akademiyasi" },
                new[] { "YouTube", "Video darslar", "https://www.youtube.com/@kompyuter_akademiyasi" },
                new[] { "To'liq kurs", "Kompyuter savodxonligi kursi", "https://www.kompyuter-savodxonligi.uz/" },
                new[] { "Maqola va videolar", "IT va kompyuter bo'yicha foydali materiallar", "https://umaxmudov.uz/" }
            })
            {
                string url = l[2];
                var sp = new StackPanel();
                sp.Children.Add(T.Text(l[0], 15, true));
                sp.Children.Add(T.Text(l[1], 14, false, T.Muted));
                var u = T.Text(url, 13, false, T.Blue);
                u.Margin = new Thickness(0, 8, 0, 0);
                sp.Children.Add(u);
                var card = T.Card(sp, 18);
                card.Width = 400;
                card.Margin = new Thickness(0, 0, 14, 14);
                card.Cursor = System.Windows.Input.Cursors.Hand;
                card.MouseLeftButtonUp += (o, e) => OpenUrl(url);
                grid.Children.Add(card);
            }
            return Frame("Havolalar", "Bosilsa brauzerda ochiladi", grid);
        }

        public static void OpenUrl(string url)
        {
            try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch { }
        }

        public static UIElement Report()
        {
            var log = new StackPanel();
            if (Session.Log.Count == 0 && Session.Hardware.Count == 0)
                log.Children.Add(new TextBlock { Text = "Hisobot uchun hozircha ma'lumot yo'q. Avval tekshiruv yoki sozlamalarni bajaring.", Margin = new Thickness(18, 16, 18, 16), Foreground = T.Muted, TextWrapping = TextWrapping.Wrap });
            foreach (var h in Session.Hardware)
            {
                var row = new DockPanel { MinHeight = 46, Margin = new Thickness(18, 4, 18, 4) };
                var b = T.Badge(T.LabelOf(h[1]), T.KindOf(h[1]));
                DockPanel.SetDock(b, Dock.Right);
                row.Children.Add(b);
                row.Children.Add(T.Text(h[2] + ": " + h[3], 14));
                log.Children.Add(row);
                log.Children.Add(T.Divider());
            }
            foreach (var it in Session.Log)
            {
                var row = new DockPanel { MinHeight = 46, Margin = new Thickness(18, 4, 18, 4) };
                var b = T.Badge(it.Status == "OK" ? "Tayyor" : "Diqqat", it.Status == "OK" ? "ok" : "wr");
                DockPanel.SetDock(b, Dock.Right);
                row.Children.Add(b);
                row.Children.Add(T.Text(it.Area + ": " + it.Text, 14));
                log.Children.Add(row);
                log.Children.Add(T.Divider());
            }
            var status = T.Text("", 13, false, T.Muted);
            var bar = new DockPanel { LastChildFill = false };
            var left = T.HStack(T.Btn("Papkani ochish", () => { try { Process.Start("explorer.exe", "\"" + Session.ReportDir + "\""); } catch { } }));
            DockPanel.SetDock(left, Dock.Left);
            var right = T.HStack(status, T.Btn("Brauzerda ochish", () => { string p = SaveReport(); status.Text = p; try { Process.Start(new ProcessStartInfo(p) { UseShellExecute = true }); } catch { } }, true));
            DockPanel.SetDock(right, Dock.Right);
            bar.Children.Add(left);
            bar.Children.Add(right);
            var g = new Grid();
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.Children.Add(new ScrollViewer { Content = T.Card(log), VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
            var bc = T.Card(bar, 14);
            bc.Margin = new Thickness(0, 14, 0, 0);
            Grid.SetRow(bc, 1);
            g.Children.Add(bc);
            return Frame("Hisobot", "Mijozga ko'rsatish uchun HTML hisobot", g);
        }

        private static string H(string s) { return System.Net.WebUtility.HtmlEncode(s ?? ""); }

        public static string SaveReport()
        {
            var sb = new StringBuilder();
            sb.Append("<!doctype html><html lang=\"uz\"><head><meta charset=\"utf-8\"><title>KA Windows Master hisobot</title><style>");
            sb.Append("body{font-family:Segoe UI,Arial,sans-serif;background:#eef1f5;color:#1c2430;margin:0;padding:24px}.w{max-width:860px;margin:auto}");
            sb.Append(".h{background:#12304f;color:#fff;border-radius:10px;padding:20px 24px}.c{background:#fff;border:1px solid #dfe4ea;border-radius:10px;padding:16px 20px;margin-top:14px}");
            sb.Append("table{border-collapse:collapse;width:100%;font-size:14px}td,th{text-align:left;padding:8px 10px;border-bottom:1px solid #dfe4ea}");
            sb.Append(".OK{color:#126b3a;font-weight:600}.WARN{color:#8a5a00;font-weight:600}.ERR{color:#b3261e;font-weight:600}a{color:#0b5cad}</style></head><body><div class=\"w\">");
            sb.Append("<div class=\"h\"><div style=\"font-size:12px;letter-spacing:1px;color:#b9d3ee\">KA WINDOWS MASTER · HISOBOT</div><h1 style=\"margin:6px 0\">" + H(Environment.MachineName) + " — " + H(OsName()) + "</h1>");
            sb.Append("<div>Sana: " + DateTime.Now.ToString("dd/MM/yyyy HH:mm") + "</div></div>");
            if (Session.Hardware.Count > 0)
            {
                sb.Append("<div class=\"c\"><h2 style=\"font-size:16px\">Uskuna tekshiruvi</h2><table><tr><th>Qism</th><th>Natija</th><th>Izoh</th></tr>");
                foreach (var h in Session.Hardware) sb.Append("<tr><td>" + H(h[2]) + "</td><td class=\"" + H(h[1]) + "\">" + H(T.LabelOf(h[1])) + "</td><td>" + H(h[3]) + "</td></tr>");
                sb.Append("</table></div>");
            }
            if (Session.Log.Count > 0)
            {
                sb.Append("<div class=\"c\"><h2 style=\"font-size:16px\">Bajarilgan amallar</h2><table><tr><th>Vaqt</th><th>Bo'lim</th><th>Amal</th><th>Holat</th></tr>");
                foreach (var it in Session.Log) sb.Append("<tr><td>" + it.Time.ToString("HH:mm") + "</td><td>" + H(it.Area) + "</td><td>" + H(it.Text) + "</td><td class=\"" + (it.Status == "OK" ? "OK" : "WARN") + "\">" + (it.Status == "OK" ? "Tayyor" : "Diqqat") + "</td></tr>");
                sb.Append("</table></div>");
            }
            sb.Append("<div class=\"c\"><h2 style=\"font-size:16px\">Havolalar</h2><p style=\"line-height:1.8;margin:0\">Telegram: <a href=\"https://t.me/Kompyuter_Akademiyasi\">t.me/Kompyuter_Akademiyasi</a><br>YouTube: <a href=\"https://www.youtube.com/@kompyuter_akademiyasi\">@kompyuter_akademiyasi</a><br>To'liq kurs: <a href=\"https://www.kompyuter-savodxonligi.uz/\">kompyuter-savodxonligi.uz</a><br>Maqola va videolar: <a href=\"https://umaxmudov.uz/\">umaxmudov.uz</a></p></div></div></body></html>");
            string path = Path.Combine(Session.ReportDir, "report.html");
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
            return path;
        }
    }
}
