using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace KA
{
    public class HardwarePage
    {
        private WrapPanel _cards;
        private TextBlock _status;
        private StackPanel _log;
        private Panel _bar;

        public UIElement Build()
        {
            _cards = new WrapPanel();
            _status = T.Text("", 13, false, T.Muted);
            _log = new StackPanel();

            var top = new WrapPanel();
            top.Children.Add(T.Btn("Avtomatik tekshiruv", () => _ = Check(), true));
            top.Children.Add(T.Btn("Windows Update orqali drayverlar", () => _ = Wu()));
            top.Children.Add(T.Btn("Offline drayverlar", () => _ = Offline()));
            _bar = top;

            var sp = new StackPanel();
            sp.Children.Add(top);
            _status.Margin = new Thickness(0, 0, 0, 10);
            sp.Children.Add(_status);
            sp.Children.Add(_cards);
            _log.Margin = new Thickness(0, 6, 0, 0);
            sp.Children.Add(_log);
            Render();
            return Pages.Frame("Uskuna va drayverlar", "Windows o'rnatilgandan keyingi tekshiruv", new ScrollViewer { Content = sp, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        }

        private void Render()
        {
            _cards.Children.Clear();
            if (Session.Hardware.Count == 0)
            {
                _status.Text = "Boshlash uchun \"Avtomatik tekshiruv\" tugmasini bosing.";
                return;
            }
            foreach (var h in Session.Hardware)
            {
                var sp = new StackPanel();
                sp.Children.Add(T.Text(h[2], 15, true));
                var d = T.Text(h[3], 13, false, T.Muted);
                d.Margin = new Thickness(0, 6, 0, 10);
                sp.Children.Add(d);
                var b = T.Badge(T.LabelOf(h[1]), T.KindOf(h[1]));
                b.Margin = new Thickness(0);
                b.HorizontalAlignment = HorizontalAlignment.Left;
                sp.Children.Add(b);
                var c = T.Card(sp, 16);
                c.Width = 300;
                c.MinHeight = 120;
                c.Margin = new Thickness(0, 0, 14, 14);
                _cards.Children.Add(c);
            }
        }

        private async Task Check()
        {
            _bar.IsEnabled = false;
            _status.Text = "Tekshirilmoqda, 20-40 soniya...";
            var res = await Ps.RunEmbedded("Hardware.ps1", "-Action check");
            Session.Hardware.Clear();
            foreach (var l in res)
            {
                var p = l.Split('|', 4);
                if (p.Length == 4) Session.Hardware.Add(p);
            }
            _status.Text = Session.Hardware.Count == 0 ? "Tekshiruv natija bermadi." : "Tekshiruv tugadi. Natijalar hisobotga yoziladi.";
            Render();
            _bar.IsEnabled = true;
        }

        private async Task Wu()
        {
            _bar.IsEnabled = false;
            _status.Text = "Windows Update drayverlarni qidiryapti, bu bir necha daqiqa olishi mumkin...";
            _log.Children.Clear();
            var res = await Ps.RunEmbedded("Hardware.ps1", "-Action wudrivers", l => Application.Current.Dispatcher.BeginInvoke(new Action(() =>
            {
                var p = l.Split('|', 4);
                if (p.Length == 4 && p[0] == "wu") _log.Children.Add(T.Text(p[2] + ": " + p[3], 13, false, T.Muted));
            })));
            foreach (var l in res)
            {
                var p = l.Split('|', 4);
                if (p.Length == 4 && p[0] == "wu" && p[1] != "INFO") { Session.Add("Drayverlar", p[3], p[1] == "OK" ? "OK" : "ERR"); _status.Text = p[3]; }
            }
            _bar.IsEnabled = true;
        }

        private async Task Offline()
        {
            string dir = Path.Combine(Path.GetDirectoryName(Environment.ProcessPath) ?? ".", "Drivers");
            try { Directory.CreateDirectory(dir); } catch { }
            _bar.IsEnabled = false;
            _status.Text = "Drivers\\ papkasidagi drayverlar o'rnatilmoqda...";
            var res = await Ps.RunEmbedded("Hardware.ps1", "-Action offline -Path \"" + dir + "\"");
            foreach (var l in res)
            {
                var p = l.Split('|', 4);
                if (p.Length == 4) { _status.Text = p[3] + "  (" + dir + ")"; Session.Add("Drayverlar", p[3], p[1] == "OK" ? "OK" : "ERR"); }
            }
            _bar.IsEnabled = true;
        }
    }
}
