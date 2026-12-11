using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace KA
{
    public class Prog
    {
        public string Name, Publisher, Kind, Uninstall, Quiet, InstallLoc, KeyPath, FullName, Version;
        public bool IsMsi, Junk, SystemLike;
        public long SizeKB;
    }

    public class Leftover
    {
        public string Kind; // Papka | Reyestr | Xizmat
        public string Path;
        public string Owner;
        public bool Strong;
        public bool Selected;
    }

    public static class Uninstaller
    {
        static readonly string[] JunkWords =
        {
            "mcafee", "wildtangent", "norton", "candy crush", "candycrush", "bubble witch", "farmville", "king.com",
            "bingnews", "bingweather", "bingsearch", "clipchamp", "microsoft.todos", "msteams", "microsoftteams",
            "microsoft teams", "xbox", "solitaire", "mahjong", "tiktok", "instagram", "facebook", "disney", "netflix",
            "amazonprimevideo", "spotify", "skype", "getstarted", "feedbackhub", "windowsfeedback", "yourphone",
            "zunevideo", "zunemusic", "mixedreality", "3dviewer", "3dbuilder", "print3d", "microsoft.people",
            "windowsmaps", "officehub", "powerautomate", "devhome", "hp wolf", "hp support", "myhp", "booking.com", "ask toolbar", "conduit"
        };

        static readonly string[] SystemWords =
        {
            "driver", "drayver", "redistributable", "runtime", ".net", "webview2", "visual c++", "vulkan", "directx",
            "chipset", "management engine", "bluetooth", "audio", "realtek", "nvidia", "geforce", "amd software", "intel(r)"
        };

        static readonly HashSet<string> Protected = new HashSet<string>
        {
            "microsoft", "windows", "common files", "windowsapps", "packages", "temp", "intel", "nvidia corporation", "amd",
            "google", "mozilla", "program files", "system32", "appdata", "microsoft shared", "windows nt", "reference assemblies",
            "dotnet", "modifiableWindowsApps", "programs", "package cache", "uninstall information", "installer", "classes", "policies"
        };

        public static bool IsJunk(string s)
        {
            string l = (s ?? "").ToLowerInvariant();
            return JunkWords.Any(w => l.Contains(w));
        }

        public static List<Prog> ListWin32()
        {
            var res = new List<Prog>();
            var seen = new HashSet<string>();
            var roots = new List<(RegistryKey, string)>
            {
                (Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall"),
                (Registry.LocalMachine, @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"),
                (Registry.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall")
            };
            foreach (var (hive, path) in roots)
            {
                try
                {
                    using (var k = hive.OpenSubKey(path))
                    {
                        if (k == null) continue;
                        foreach (var sn in k.GetSubKeyNames())
                        {
                            try
                            {
                                using (var sk = k.OpenSubKey(sn))
                                {
                                    string name = sk.GetValue("DisplayName") as string;
                                    if (string.IsNullOrWhiteSpace(name)) continue;
                                    if (Convert.ToInt32(sk.GetValue("SystemComponent") ?? 0) == 1) continue;
                                    if (sk.GetValue("ParentKeyName") != null) continue;
                                    if (Regex.IsMatch(name, @"^(KB\d+|Update for|Security Update|Hotfix)", RegexOptions.IgnoreCase)) continue;
                                    string uninst = sk.GetValue("UninstallString") as string;
                                    string quiet = sk.GetValue("QuietUninstallString") as string;
                                    if (string.IsNullOrWhiteSpace(uninst) && string.IsNullOrWhiteSpace(quiet)) continue;
                                    string id = name + "|" + (sk.GetValue("DisplayVersion") as string);
                                    if (!seen.Add(id)) continue;
                                    var p = new Prog
                                    {
                                        Name = name,
                                        Publisher = (sk.GetValue("Publisher") as string) ?? "",
                                        Version = (sk.GetValue("DisplayVersion") as string) ?? "",
                                        Kind = "Win32",
                                        Uninstall = uninst,
                                        Quiet = quiet,
                                        InstallLoc = ((sk.GetValue("InstallLocation") as string) ?? "").Trim().Trim('"'),
                                        KeyPath = (hive == Registry.LocalMachine ? "HKLM\\" : "HKCU\\") + path + "\\" + sn,
                                        IsMsi = Convert.ToInt32(sk.GetValue("WindowsInstaller") ?? 0) == 1 && Regex.IsMatch(sn, @"^\{[0-9A-Fa-f\-]{36}\}$"),
                                        SizeKB = Convert.ToInt64(sk.GetValue("EstimatedSize") ?? 0)
                                    };
                                    if (p.IsMsi) p.FullName = sn;
                                    p.Junk = IsJunk(name) || IsJunk(p.Publisher);
                                    string ln = name.ToLowerInvariant();
                                    p.SystemLike = SystemWords.Any(w => ln.Contains(w));
                                    res.Add(p);
                                }
                            }
                            catch { }
                        }
                    }
                }
                catch { }
            }
            return res;
        }

        public static async Task<List<Prog>> ListAppx()
        {
            string script = "Get-AppxPackage -AllUsers | Where-Object { -not $_.IsFramework -and $_.SignatureKind -ne 'System' -and -not $_.NonRemovable } | ForEach-Object { Write-Output ('@@' + $_.Name + '|' + $_.PackageFullName + '|' + $_.Version) }";
            var lines = await Ps.RunScript(script);
            var res = new List<Prog>();
            var seen = new HashSet<string>();
            foreach (var l in lines)
            {
                var p = l.Split('|');
                if (p.Length < 3 || !seen.Add(p[0])) continue;
                var pr = new Prog { Name = p[0], Publisher = "", Kind = "Appx", FullName = p[1], Version = p[2] };
                pr.Junk = IsJunk(p[0]);
                res.Add(pr);
            }
            return res;
        }

        public static string Norm(string s)
        {
            return Regex.Replace((s ?? "").ToLowerInvariant(), @"[^a-z0-9]", "");
        }

        static string FirstWord(string name)
        {
            var m = Regex.Match(name ?? "", @"[A-Za-z0-9]{5,}");
            return m.Success ? Norm(m.Value) : "";
        }

        static string CleanPub(string pub)
        {
            return Norm(Regex.Replace(pub ?? "", @"\b(inc|llc|ltd|corp|corporation|gmbh|co|company|software|limited)\b\.?", "", RegexOptions.IgnoreCase));
        }

        public static async Task<int> RunUninstall(Prog p, Action<string> say)
        {
            if (p.Kind == "Appx")
            {
                say(p.Name + ": Appx paketi olib tashlanmoqda...");
                string safe = p.FullName.Replace("'", "''");
                string nm = p.Name.Replace("'", "''");
                string sc = "Remove-AppxPackage -Package '" + safe + "' -AllUsers -ErrorAction SilentlyContinue\r\n" +
                            "Get-AppxProvisionedPackage -Online | Where-Object { $_.DisplayName -eq '" + nm + "' } | ForEach-Object { Remove-AppxProvisionedPackage -Online -PackageName $_.PackageName -ErrorAction SilentlyContinue | Out-Null }\r\n";
                await Ps.RunScript(sc);
                return 0;
            }
            string cmd = null;
            if (p.IsMsi) cmd = "msiexec.exe /x " + p.FullName + " /qn /norestart";
            else if (!string.IsNullOrWhiteSpace(p.Quiet)) cmd = p.Quiet;
            else cmd = p.Uninstall;
            say(p.Name + ": rasmiy o'chirgich ishlayapti...");
            return await Task.Run(() =>
            {
                try
                {
                    var psi = new ProcessStartInfo("cmd.exe", "/c \"" + cmd + "\"") { UseShellExecute = false, CreateNoWindow = true };
                    using (var pr = Process.Start(psi))
                    {
                        pr.WaitForExit(15 * 60 * 1000);
                        return pr.HasExited ? pr.ExitCode : -1;
                    }
                }
                catch { return -2; }
            });
        }

        static bool Shared(string key, Prog p, List<Prog> others)
        {
            if (others == null) return true;
            return others.Any(o => o.Name != p.Name && (FirstWord(o.Name) == key || CleanPub(o.Publisher) == key));
        }

        static bool IsProtectedName(string n)
        {
            return Protected.Contains((n ?? "").ToLowerInvariant());
        }

        public static List<Leftover> Scan(Prog p, List<Prog> others)
        {
            var res = new List<Leftover>();
            if (p.Kind == "Appx")
            {
                string baseN = Norm(p.Name.Split('.').Last());
                string pk = Environment.GetEnvironmentVariable("LOCALAPPDATA") + @"\Packages";
                try
                {
                    foreach (var d in Directory.GetDirectories(pk))
                    {
                        string dn = Path.GetFileName(d);
                        if (dn.StartsWith(p.Name + "_", StringComparison.OrdinalIgnoreCase))
                            res.Add(new Leftover { Kind = "Papka", Path = d, Owner = p.Name, Strong = true, Selected = true });
                    }
                }
                catch { }
                return res;
            }
            string nameKey = Norm(p.Name);
            string firstKey = FirstWord(p.Name);
            string pubKey = CleanPub(p.Publisher);
            var dirs = new List<string>();
            string pf = Environment.GetEnvironmentVariable("ProgramFiles");
            string pf86 = Environment.GetEnvironmentVariable("ProgramFiles(x86)");
            string pd = Environment.GetEnvironmentVariable("ProgramData");
            string la = Environment.GetEnvironmentVariable("LOCALAPPDATA");
            string ra = Environment.GetEnvironmentVariable("APPDATA");
            var roots = new List<string> { pf, pf86, pd, la, ra, la == null ? null : Path.Combine(la, "Programs") };
            var seenPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (!string.IsNullOrWhiteSpace(p.InstallLoc) && Directory.Exists(p.InstallLoc))
            {
                string name = Path.GetFileName(p.InstallLoc.TrimEnd('\\'));
                bool isRoot = roots.Any(r => r != null && string.Equals(r.TrimEnd('\\'), p.InstallLoc.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase));
                if (!isRoot && !IsProtectedName(name) && p.InstallLoc.Length > 12 && seenPaths.Add(p.InstallLoc))
                    res.Add(new Leftover { Kind = "Papka", Path = p.InstallLoc, Owner = p.Name, Strong = true, Selected = true });
            }
            foreach (var r in roots)
            {
                if (string.IsNullOrEmpty(r) || !Directory.Exists(r)) continue;
                string[] sub;
                try { sub = Directory.GetDirectories(r); } catch { continue; }
                foreach (var d in sub)
                {
                    string dn = Path.GetFileName(d);
                    if (IsProtectedName(dn)) continue;
                    string k = Norm(dn);
                    if (k.Length < 4) continue;
                    bool strong = k == nameKey;
                    if (!strong && ((firstKey.Length >= 5 && k == firstKey) || (pubKey.Length >= 4 && k == pubKey))) strong = !Shared(k, p, others);
                    bool weak = !strong && ((firstKey.Length >= 5 && k == firstKey) || (pubKey.Length >= 4 && k == pubKey));
                    if ((strong || weak) && seenPaths.Add(d))
                        res.Add(new Leftover { Kind = "Papka", Path = d, Owner = p.Name, Strong = strong, Selected = strong });
                }
            }
            var regRoots = new List<(RegistryKey, string, string)>
            {
                (Registry.LocalMachine, "HKLM", @"SOFTWARE"),
                (Registry.LocalMachine, "HKLM", @"SOFTWARE\WOW6432Node"),
                (Registry.CurrentUser, "HKCU", @"SOFTWARE")
            };
            foreach (var (hive, hn, path) in regRoots)
            {
                try
                {
                    using (var k = hive.OpenSubKey(path))
                    {
                        if (k == null) continue;
                        foreach (var sn in k.GetSubKeyNames())
                        {
                            if (IsProtectedName(sn)) continue;
                            string key = Norm(sn);
                            if (key.Length < 4) continue;
                            bool strong = key == nameKey;
                            if (!strong && ((firstKey.Length >= 5 && key == firstKey) || (pubKey.Length >= 4 && key == pubKey))) strong = !Shared(key, p, others);
                            bool weak = !strong && ((firstKey.Length >= 5 && key == firstKey) || (pubKey.Length >= 4 && key == pubKey));
                            if (strong || weak)
                                res.Add(new Leftover { Kind = "Reyestr", Path = hn + "\\" + path + "\\" + sn, Owner = p.Name, Strong = strong, Selected = strong });
                        }
                    }
                }
                catch { }
            }
            // O'chirish kaliti hanuz bor bo'lsa
            try
            {
                string kp = p.KeyPath;
                var hive = kp.StartsWith("HKLM") ? Registry.LocalMachine : Registry.CurrentUser;
                string sub = kp.Substring(kp.IndexOf('\\') + 1);
                using (var kk = hive.OpenSubKey(sub))
                {
                    if (kk != null) res.Add(new Leftover { Kind = "Reyestr", Path = kp, Owner = p.Name, Strong = true, Selected = true });
                }
            }
            catch { }
            // Xizmatlar: ImagePath topilgan papkalarga ishora qilsa
            try
            {
                using (var sv = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services"))
                {
                    foreach (var sn in sv.GetSubKeyNames())
                    {
                        try
                        {
                            using (var s = sv.OpenSubKey(sn))
                            {
                                string img = s.GetValue("ImagePath") as string;
                                if (string.IsNullOrEmpty(img)) continue;
                                foreach (var lf in res.Where(x => x.Kind == "Papka" && x.Strong))
                                {
                                    if (img.IndexOf(lf.Path, StringComparison.OrdinalIgnoreCase) >= 0)
                                    {
                                        res.Add(new Leftover { Kind = "Xizmat", Path = sn, Owner = p.Name, Strong = true, Selected = true });
                                        break;
                                    }
                                }
                            }
                        }
                        catch { }
                    }
                }
            }
            catch { }
            return res;
        }

        public static string Delete(Leftover l, string backupDir, int n)
        {
            try
            {
                if (l.Kind == "Papka")
                {
                    if (!Directory.Exists(l.Path)) return "yo'q edi";
                    Directory.Delete(l.Path, true);
                    return Directory.Exists(l.Path) ? "to'liq o'chmadi" : "OK";
                }
                if (l.Kind == "Reyestr")
                {
                    Directory.CreateDirectory(backupDir);
                    var psi = new ProcessStartInfo("reg.exe", "export \"" + l.Path + "\" \"" + Path.Combine(backupDir, "backup_" + n + ".reg") + "\" /y") { UseShellExecute = false, CreateNoWindow = true };
                    using (var pr = Process.Start(psi)) { pr.WaitForExit(20000); }
                    int i = l.Path.IndexOf('\\');
                    string hn = l.Path.Substring(0, i);
                    string sub = l.Path.Substring(i + 1);
                    var hive = hn == "HKLM" ? Registry.LocalMachine : Registry.CurrentUser;
                    hive.DeleteSubKeyTree(sub, false);
                    return "OK";
                }
                if (l.Kind == "Xizmat")
                {
                    var psi = new ProcessStartInfo("sc.exe", "delete \"" + l.Path + "\"") { UseShellExecute = false, CreateNoWindow = true };
                    using (var pr = Process.Start(psi)) { pr.WaitForExit(15000); }
                    return "OK";
                }
            }
            catch (Exception ex) { return "xato: " + ex.Message; }
            return "?";
        }
    }
}
