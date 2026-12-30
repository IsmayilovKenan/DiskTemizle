using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace DiskTemizle
{
    public class Prog
    {
        public string Name { get; set; }
        public string Publisher { get; set; }
        public string Version { get; set; }
        public long Bytes;
        public string Command;
        public string Location;
        public ImageSource Icon { get; set; }
        public string Size { get { return Bytes > 0 ? App.Format(Bytes) : "—"; } }
        public string Letter { get { return Icon == null ? Name.Substring(0, 1).ToUpper() : ""; } }
    }

    // Quraşdırılmis proqramlarin siyahisi (registry)
    public static class Installed
    {
        const string KeyPath = @"Software\Microsoft\Windows\CurrentVersion\Uninstall";

        public static List<Prog> All()
        {
            SortedDictionary<string, Prog> found = new SortedDictionary<string, Prog>(StringComparer.CurrentCultureIgnoreCase);
            Read(RegistryHive.LocalMachine, RegistryView.Registry64, found);
            Read(RegistryHive.LocalMachine, RegistryView.Registry32, found);
            Read(RegistryHive.CurrentUser, RegistryView.Default, found);
            return new List<Prog>(found.Values);
        }

        static void Read(RegistryHive hive, RegistryView view, IDictionary<string, Prog> found)
        {
            using (RegistryKey root = RegistryKey.OpenBaseKey(hive, view))
            using (RegistryKey list = root.OpenSubKey(KeyPath))
            {
                if (list == null) return;
                foreach (string id in list.GetSubKeyNames())
                {
                    try
                    {
                        using (RegistryKey k = list.OpenSubKey(id))
                        {
                            string name = k.GetValue("DisplayName") as string;
                            string cmd = k.GetValue("UninstallString") as string;
                            // sistem komponentleri ve yenilemeler gosterilmir
                            if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(cmd)) continue;
                            if (Convert.ToInt32(k.GetValue("SystemComponent", 0)) == 1) continue;
                            if (k.GetValue("ParentKeyName") != null) continue;
                            Prog p = new Prog();
                            p.Name = name.Trim();
                            p.Publisher = k.GetValue("Publisher") as string;
                            p.Version = k.GetValue("DisplayVersion") as string;
                            p.Bytes = Convert.ToInt64(k.GetValue("EstimatedSize", 0)) * 1024;
                            p.Command = cmd;
                            p.Location = k.GetValue("InstallLocation") as string;
                            p.Icon = LoadIcon(k.GetValue("DisplayIcon") as string, cmd);
                            if (p.Name.Length > 0) found[p.Name] = p;
                        }
                    }
                    catch (Exception) { } // xarab qeyd kecilir
                }
            }
        }

        static ImageSource LoadIcon(string displayIcon, string command)
        {
            string path = displayIcon;
            if (!string.IsNullOrEmpty(path))
            {
                int comma = path.LastIndexOf(',');
                if (comma > 2) path = path.Substring(0, comma);
                path = path.Trim().Trim('"');
            }
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) { string args; Split(command, out path, out args); }
            if (!File.Exists(path) || path.EndsWith("msiexec.exe", StringComparison.OrdinalIgnoreCase)) return null;
            try
            {
                using (System.Drawing.Icon icon = System.Drawing.Icon.ExtractAssociatedIcon(path))
                {
                    BitmapSource b = Imaging.CreateBitmapSourceFromHIcon(icon.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                    b.Freeze();
                    return b;
                }
            }
            catch (Exception) { return null; }
        }

        public static void Split(string command, out string file, out string args)
        {
            string c = Environment.ExpandEnvironmentVariables(command).Trim();
            if (c.StartsWith("\""))
            {
                int q = c.IndexOf('"', 1);
                if (q < 0) q = c.Length;
                file = c.Substring(1, q - 1);
                args = q + 1 < c.Length ? c.Substring(q + 1).Trim() : "";
                return;
            }
            int e = c.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
            if (e < 0) { file = c; args = ""; return; }
            file = c.Substring(0, e + 4);
            args = c.Substring(e + 4).Trim();
        }

        // Proqramin oz silicisini isledir
        public static Process Uninstall(Prog p)
        {
            string file, args;
            Split(p.Command, out file, out args);
            if (Path.GetFileNameWithoutExtension(file).Equals("msiexec", StringComparison.OrdinalIgnoreCase))
                args = args.Replace("/I{", "/X{").Replace("/i{", "/X{");
            ProcessStartInfo s = new ProcessStartInfo(file, args);
            s.UseShellExecute = true; // lazim olsa Windows admin icazesi sorusur
            return Process.Start(s);
        }
    }
}
