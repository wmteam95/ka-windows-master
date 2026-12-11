using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;

namespace KA
{
    public static class Ps
    {
        private static string _dir;

        public static string Dir
        {
            get
            {
                if (_dir == null)
                {
                    _dir = Path.Combine(Path.GetTempPath(), "KAWM_engine");
                    Directory.CreateDirectory(_dir);
                }
                return _dir;
            }
        }

        public static string Extract(string name)
        {
            var asm = Assembly.GetExecutingAssembly();
            string target = Path.Combine(Dir, name);
            using (var s = asm.GetManifestResourceStream(name))
            using (var r = new StreamReader(s, Encoding.UTF8))
            {
                File.WriteAllText(target, r.ReadToEnd(), new UTF8Encoding(true));
            }
            return target;
        }

        public static string WriteText(string fileName, string content)
        {
            string target = Path.Combine(Dir, fileName);
            File.WriteAllText(target, content, new UTF8Encoding(true));
            return target;
        }

        // Skriptni ishga tushiradi. "@@" bilan boshlangan qatorlar qaytariladi.
        public static Task<List<string>> RunFile(string scriptPath, string args, Action<string> onLine = null)
        {
            return Task.Run(() =>
            {
                var res = new List<string>();
                try
                {
                    var psi = new ProcessStartInfo
                    {
                        FileName = "powershell.exe",
                        Arguments = "-NoProfile -ExecutionPolicy Bypass -File \"" + scriptPath + "\" " + args,
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        StandardOutputEncoding = Encoding.UTF8
                    };
                    using (var p = Process.Start(psi))
                    {
                        p.ErrorDataReceived += (o, e) => { };
                        p.BeginErrorReadLine();
                        string line;
                        while ((line = p.StandardOutput.ReadLine()) != null)
                        {
                            if (line.StartsWith("@@"))
                            {
                                string l = line.Substring(2);
                                res.Add(l);
                                if (onLine != null) onLine(l);
                            }
                        }
                        p.WaitForExit();
                    }
                }
                catch (Exception ex)
                {
                    res.Add("ERR|" + ex.Message);
                }
                return res;
            });
        }

        public static Task<List<string>> RunEmbedded(string name, string args, Action<string> onLine = null)
        {
            string path = Extract(name);
            return RunFile(path, args, onLine);
        }

        public static Task<List<string>> RunScript(string content, Action<string> onLine = null)
        {
            string head = "[Console]::OutputEncoding = [System.Text.Encoding]::UTF8\r\n";
            string path = WriteText("tmp_" + Guid.NewGuid().ToString("N") + ".ps1", head + content);
            return RunFile(path, "", onLine);
        }
    }

    public class LogItem
    {
        public DateTime Time;
        public string Area;
        public string Text;
        public string Status;
    }

    public static class Session
    {
        public static List<LogItem> Log = new List<LogItem>();
        public static List<string[]> Hardware = new List<string[]>();
        public static bool RestorePointDone;
        private static string _reports;

        public static void Add(string area, string text, string status)
        {
            Log.Add(new LogItem { Time = DateTime.Now, Area = area, Text = text, Status = status });
        }

        public static string ReportDir
        {
            get
            {
                if (_reports == null)
                {
                    string name = Environment.MachineName + "_" + DateTime.Now.ToString("dd-MM-yyyy");
                    string exeDir = Path.GetDirectoryName(Environment.ProcessPath) ?? Path.GetTempPath();
                    string dir = Path.Combine(exeDir, "Reports", name);
                    try
                    {
                        Directory.CreateDirectory(dir);
                        string probe = Path.Combine(dir, ".w");
                        File.WriteAllText(probe, "x");
                        File.Delete(probe);
                    }
                    catch
                    {
                        dir = Path.Combine(Path.GetTempPath(), "KA-WindowsMaster_" + name);
                        Directory.CreateDirectory(dir);
                    }
                    _reports = dir;
                }
                return _reports;
            }
        }
    }
}
