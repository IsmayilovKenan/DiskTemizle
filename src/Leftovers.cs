using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using Microsoft.VisualBasic.FileIO;
using Microsoft.Win32;

namespace DiskTemizle
{
    public class Leftover
    {
        public string Type { get; set; }   // Qovluq | Qısayol | Registr
        public string Path { get; set; }
        public bool Checked { get; set; }
        public string Note { get; set; }
    }

    // Silinen proqramdan qalan qovluq, qisayol ve registr acarlari.
    // Yalniz adi TAM uygun gelenler teklif olunur.
    public static class Leftovers
    {
        static readonly List<string> Generic = new List<string>(new string[] {
            "microsoft", "windows", "windowsnt", "commonfiles", "common", "google", "mozilla", "adobe", "intel", "nvidia", "amd",
            "programs", "temp", "packages", "local", "data", "app", "apps", "software", "classes", "policies", "clients",
            "setup", "update", "tools", "wow6432node", "registeredapplications" });

        static string Norm(string s)
        {
            return s == null ? "" : Regex.Replace(s.ToLowerInvariant(), @"[^\p{L}\p{Nd}+#]", "");
        }

        // "7-Zip 24.08 (x64)" -> "7-Zip"
        static string Clean(string name)
        {
            string s = Regex.Replace(name, @"\(.*?\)|\[.*?\]", " ");
            s = Regex.Replace(s, @"\b(version|ver\.?|x64|x86|64-bit|32-bit)\b", " ", RegexOptions.IgnoreCase);
            s = Regex.Replace(s, @"\s+v?\d+(\.\d+)+\S*", " ");
            return s.Trim(' ', '-');
        }

        static bool Usable(string norm) { return norm.Length >= 3 && !Generic.Contains(norm); }

        public static List<Leftover> Find(Prog p, List<Prog> others)
        {
            List<Leftover> found = new List<Leftover>();
            List<string> names = new List<string>();
            AddName(names, p.Name);
            AddName(names, Clean(p.Name));

            // yayimci\proqram formasi: Google\Chrome
            string publisher = "", child = "";
            if (!string.IsNullOrEmpty(p.Publisher))
            {
                string first = p.Publisher.Split(' ', ',', '.')[0];
                publisher = Norm(first);
                string clean = Clean(p.Name);
                if (clean.StartsWith(first + " ", StringComparison.OrdinalIgnoreCase)) child = Norm(clean.Substring(first.Length));
                else child = Norm(clean);
            }

            // hele qurasdirilmis proqramlara aid olan hec neye toxunulmur
            foreach (Prog o in others)
                if (names.Contains(Norm(o.Name)) || names.Contains(Norm(Clean(o.Name)))) return found;

            string pf = Environment.GetEnvironmentVariable("ProgramW6432") ?? Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

            if (!string.IsNullOrEmpty(p.Location))
                AddFolder(found, p.Location.Trim().Trim('"').TrimEnd('\\'), others, true);

            foreach (string root in new string[] { pf, Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), local + @"\Programs" })
                Folders(found, root, names, publisher, child, others, true);
            foreach (string root in new string[] { local, Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData) })
                Folders(found, root, names, publisher, child, others, false);

            foreach (Environment.SpecialFolder f in new Environment.SpecialFolder[] { Environment.SpecialFolder.Programs, Environment.SpecialFolder.CommonPrograms, Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.CommonDesktopDirectory })
                Shortcuts(found, Environment.GetFolderPath(f), names);

            foreach (string hive in new string[] { @"HKCU\Software", @"HKLM\Software", @"HKLM\Software\WOW6432Node" })
                Registry_(found, hive, names, publisher, child);
            return found;
        }

        static void AddName(List<string> names, string name)
        {
            string n = Norm(name);
            if (Usable(n) && !names.Contains(n)) names.Add(n);
        }

        static void Folders(List<Leftover> found, string root, List<string> names, string publisher, string child, List<Prog> others, bool program)
        {
            if (!Directory.Exists(root)) return;
            foreach (string dir in SafeDirs(root))
            {
                string n = Norm(System.IO.Path.GetFileName(dir));
                if (names.Contains(n)) AddFolder(found, dir, others, program);
                else if (publisher.Length >= 3 && n == publisher && Usable(child))
                    foreach (string sub in SafeDirs(dir))
                        if (Norm(System.IO.Path.GetFileName(sub)) == child) AddFolder(found, sub, others, program);
            }
        }

        static string[] SafeDirs(string dir)
        {
            try { return Directory.GetDirectories(dir); }
            catch (Exception) { return new string[0]; }
        }

        // Umumi qovluqlar ve basqa proqramin oldugu yerler hec vaxt teklif edilmir
        public static bool Protected(string dir, List<Prog> others)
        {
            string full;
            try { full = System.IO.Path.GetFullPath(dir).TrimEnd('\\'); }
            catch (Exception) { return true; }
            string root = System.IO.Path.GetPathRoot(full).TrimEnd('\\');
            if (string.Equals(full, root, StringComparison.OrdinalIgnoreCase)) return true;
            if (Inside(full, Environment.GetFolderPath(Environment.SpecialFolder.Windows))) return true;
            foreach (Environment.SpecialFolder f in Enum.GetValues(typeof(Environment.SpecialFolder)))
            {
                string special = Environment.GetFolderPath(f);
                // ozu ve ya valideyni xususi qovluqdursa
                if (special.Length > 0 && Inside(special, full)) return true;
            }
            string name = Norm(System.IO.Path.GetFileName(full));
            if (Generic.Contains(name) || name == "programfiles" || name == "downloads" || name == "users") return true;
            foreach (Prog o in others)
                if (!string.IsNullOrEmpty(o.Location) && Inside(o.Location.Trim().Trim('"').TrimEnd('\\'), full)) return true;
            return false;
        }

        static bool Inside(string path, string parent)
        {
            if (path.Length == 0 || parent.Length == 0) return false;
            return (path.TrimEnd('\\') + "\\").StartsWith(parent.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase);
        }

        static void AddFolder(List<Leftover> found, string dir, List<Prog> others, bool program)
        {
            if (!Directory.Exists(dir) || Protected(dir, others)) return;
            if (found.Exists(delegate(Leftover l) { return string.Equals(l.Path, dir, StringComparison.OrdinalIgnoreCase); })) return;
            found.Add(new Leftover { Type = L.T("Qovluq"), Path = dir, Checked = program,
                Note = program ? L.T("proqramın faylları") : L.T("ayarlar və şəxsi məlumat ola bilər") });
        }

        static void Shortcuts(List<Leftover> found, string root, List<string> names)
        {
            if (!Directory.Exists(root)) return;
            try
            {
                foreach (string f in Directory.GetFiles(root, "*.lnk"))
                    if (names.Contains(Norm(System.IO.Path.GetFileNameWithoutExtension(f))))
                        found.Add(new Leftover { Type = L.T("Qısayol"), Path = f, Checked = true, Note = L.T("qısayol") });
            }
            catch (Exception) { }
            foreach (string d in SafeDirs(root))
                if (names.Contains(Norm(System.IO.Path.GetFileName(d))))
                    found.Add(new Leftover { Type = L.T("Qısayol"), Path = d, Checked = true, Note = L.T("Start menyusu qovluğu") });
        }

        static void Registry_(List<Leftover> found, string parent, List<string> names, string publisher, string child)
        {
            using (RegistryKey k = Open(parent, false))
            {
                if (k == null) return;
                foreach (string sub in k.GetSubKeyNames())
                {
                    string n = Norm(sub);
                    if (names.Contains(n)) AddKey(found, parent + "\\" + sub);
                    else if (publisher.Length >= 3 && n == publisher && Usable(child))
                    {
                        using (RegistryKey s = Open(parent + "\\" + sub, false))
                            if (s != null)
                                foreach (string c in s.GetSubKeyNames())
                                    if (Norm(c) == child) AddKey(found, parent + "\\" + sub + "\\" + c);
                    }
                }
            }
        }

        static void AddKey(List<Leftover> found, string key)
        {
            found.Add(new Leftover { Type = L.T("Registr"), Path = key, Checked = false, Note = L.T("Windows-dakı ayar qeydi") });
        }

        static RegistryKey Open(string path, bool write)
        {
            int i = path.IndexOf('\\');
            RegistryKey hive = path.StartsWith("HKCU") ? Registry.CurrentUser : Registry.LocalMachine;
            try { return hive.OpenSubKey(path.Substring(i + 1), write); }
            catch (Exception) { return null; }
        }

        public static string BackupDir
        {
            get { return System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"DiskTemizle\ehtiyat"); }
        }

        // Qovluq ve qisayollar sebete gedir; registr acari silinmezden evvel .reg faylina yazilir
        public static void Remove(Leftover l)
        {
            if (l.Type != L.T("Registr"))
            {
                if (Directory.Exists(l.Path))
                    FileSystem.DeleteDirectory(l.Path, UIOption.AllDialogs, RecycleOption.SendToRecycleBin);
                else if (File.Exists(l.Path))
                    FileSystem.DeleteFile(l.Path, UIOption.AllDialogs, RecycleOption.SendToRecycleBin);
                return;
            }
            Directory.CreateDirectory(BackupDir);
            string file = System.IO.Path.Combine(BackupDir, DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + ".reg");
            ProcessStartInfo s = new ProcessStartInfo("reg.exe", "export \"" + l.Path + "\" \"" + file + "\" /y");
            s.UseShellExecute = false;
            s.CreateNoWindow = true;
            using (Process p = Process.Start(s))
            {
                p.WaitForExit();
                if (p.ExitCode != 0 || !File.Exists(file)) throw new IOException(L.T("ehtiyat nüsxə alınmadı, silinmədi"));
            }
            int cut = l.Path.LastIndexOf('\\');
            using (RegistryKey parent = Open(l.Path.Substring(0, cut), true))
            {
                if (parent == null) throw new UnauthorizedAccessException(L.T("icazə yoxdur (administrator kimi açın)"));
                parent.DeleteSubKeyTree(l.Path.Substring(cut + 1));
            }
        }
    }
}
