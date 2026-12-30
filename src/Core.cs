using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.VisualBasic.FileIO;

namespace DiskTemizle
{
    public enum Kind { Junk, Bin, Big }

    public class Item
    {
        public Kind Kind;
        public string Category;
        public string Path;
        public long Size;
        public DateTime Date;
        public bool Careful;
    }

    public class Scanner
    {
        public volatile bool Cancel;
        public volatile string Current = "";
        public readonly List<Item> Results = new List<Item>();
        public long MinBytes = 100L << 20;
        public string OnlyDrive = ""; // bos = butun diskler, meselen "D:\"
        public readonly List<string> Roots = new List<string>();
        readonly List<string> skip = new List<string>();
        readonly List<string[]> junk = new List<string[]>();

        public static List<DriveInfo> Drives()
        {
            List<DriveInfo> list = new List<DriveInfo>();
            foreach (DriveInfo d in DriveInfo.GetDrives())
                if (d.DriveType == DriveType.Fixed && d.IsReady) list.Add(d);
            return list;
        }

        public void Setup()
        {
            foreach (DriveInfo d in Drives())
                if (OnlyDrive.Length == 0 || string.Equals(d.RootDirectory.FullName, OnlyDrive, StringComparison.OrdinalIgnoreCase))
                    Roots.Add(d.RootDirectory.FullName);

            // Sistem qovluqlarindan hec ne teklif edilmir
            string[] system = { "Windows", "Program Files", "Program Files (x86)", "ProgramData", "$Recycle.Bin", "System Volume Information", "Recovery", "Boot", "EFI" };
            foreach (string r in Roots)
                foreach (string n in system) skip.Add(System.IO.Path.Combine(r, n));

            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string win = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            AddJunk(L.T("Müvəqqəti fayllar"), System.IO.Path.GetTempPath().TrimEnd('\\'));
            AddJunk(L.T("Windows müvəqqəti faylları (administrator)"), win + @"\Temp");
            AddJunk(L.T("Köhnə Windows yeniləmələri (administrator)"), win + @"\SoftwareDistribution\Download");
            AddJunk(L.T("Proqram çökmə hesabatları"), local + @"\CrashDumps");
            AddJunk(L.T("npm keşi"), local + @"\npm-cache\_cacache");
            AddJunk(L.T("pip keşi"), local + @"\pip\cache");
            AddBrowser("Chrome", local + @"\Google\Chrome\User Data");
            AddBrowser("Edge", local + @"\Microsoft\Edge\User Data");
        }

        void AddBrowser(string name, string data)
        {
            if (!Directory.Exists(data)) return;
            foreach (string p in Directory.GetDirectories(data))
            {
                string profile = System.IO.Path.GetFileName(p);
                if (profile != "Default" && !profile.StartsWith("Profile ")) continue;
                AddJunk(name + L.T(" keşi (") + profile + ")", p + @"\Cache");
                AddJunk(name + L.T(" kod keşi (") + profile + ")", p + @"\Code Cache");
            }
        }

        void AddJunk(string name, string dir)
        {
            if (Roots.Exists(delegate(string r) { return dir.StartsWith(r, StringComparison.OrdinalIgnoreCase); }))
                junk.Add(new string[] { name, dir });
            skip.Add(dir);
        }

        public void Run()
        {
            DateTime old = DateTime.Now.AddDays(-1);
            foreach (string[] j in junk)
            {
                long total = 0;
                foreach (FileInfo f in Walk(j[1], false))
                    if (f.LastWriteTime < old) total += f.Length;
                if (total > 1 << 20) Add(Kind.Junk, j[0], j[1], total, DateTime.Now, false);
            }
            foreach (string root in Roots)
            {
                long bin = 0;
                foreach (FileInfo f in Walk(System.IO.Path.Combine(root, "$Recycle.Bin"), false)) bin += f.Length;
                if (bin > 1 << 20) Add(Kind.Bin, L.T("Zibil səbəti"), root, bin, DateTime.Now, false);

                foreach (FileInfo f in Walk(root, true))
                {
                    if (f.Length < MinBytes) continue;
                    string n = f.Name.ToLowerInvariant();
                    if (n == "pagefile.sys" || n == "hiberfil.sys" || n == "swapfile.sys") continue;
                    bool careful;
                    string cat = Category(f.FullName, out careful);
                    Add(Kind.Big, cat, f.FullName, f.Length, f.LastWriteTime, careful);
                }
            }
        }

        static string Category(string path, out bool careful)
        {
            careful = false;
            string p = path.ToLowerInvariant();
            string ext = System.IO.Path.GetExtension(p);
            if (p.Contains(@"\appdata\")) { careful = true; return L.T("Proqram məlumatı"); }
            if (ext == ".vhd" || ext == ".vhdx" || ext == ".vmdk" || ext == ".vdi") { careful = true; return L.T("Virtual disk"); }
            if (p.Contains(@"\downloads\")) return L.T("Yükləmələr");
            if (ext == ".mp4" || ext == ".mkv" || ext == ".avi" || ext == ".mov" || ext == ".wmv") return L.T("Video");
            if (ext == ".zip" || ext == ".rar" || ext == ".7z" || ext == ".iso") return L.T("Arxiv / disk obrazı");
            if (ext == ".exe" || ext == ".msi") return L.T("Proqram faylı");
            return L.T("Digər böyük fayl");
        }

        void Add(Kind kind, string cat, string path, long size, DateTime date, bool careful)
        {
            Item i = new Item();
            i.Kind = kind; i.Category = cat; i.Path = path; i.Size = size; i.Date = date; i.Careful = careful;
            lock (Results) Results.Add(i);
        }

        // Qisayol qovluqlarini (junction/symlink) izlemir
        IEnumerable<FileInfo> Walk(string root, bool useSkip)
        {
            Stack<string> stack = new Stack<string>();
            if (Directory.Exists(root)) stack.Push(root);
            while (stack.Count > 0 && !Cancel)
            {
                string dir = stack.Pop();
                Current = dir;
                FileSystemInfo[] entries;
                try { entries = new DirectoryInfo(dir).GetFileSystemInfos(); }
                catch { continue; }
                foreach (FileSystemInfo e in entries)
                {
                    DirectoryInfo sub = e as DirectoryInfo;
                    if (sub == null) { yield return (FileInfo)e; continue; }
                    if ((sub.Attributes & FileAttributes.ReparsePoint) != 0) continue;
                    if (useSkip && skip.Exists(delegate(string s) { return string.Equals(s, sub.FullName, StringComparison.OrdinalIgnoreCase); })) continue;
                    stack.Push(sub.FullName);
                }
            }
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        static extern int SHEmptyRecycleBin(IntPtr hwnd, string root, int flags);

        // Xeta olarsa exception atir
        public void Delete(Item item, bool toRecycleBin)
        {
            Cancel = false;
            if (item.Kind == Kind.Bin)
            {
                int hr = SHEmptyRecycleBin(IntPtr.Zero, item.Path, 7); // sual vermeden, sessiz
                if (hr != 0) Marshal.ThrowExceptionForHR(hr);
            }
            else if (item.Kind == Kind.Junk)
            {
                // yalniz 1 gunden kohne fayllar; isledilenler oldugu kimi qalir
                DateTime old = DateTime.Now.AddDays(-1);
                foreach (FileInfo f in Walk(item.Path, false))
                {
                    if (f.LastWriteTime >= old) continue;
                    try { f.Delete(); } catch { }
                }
            }
            else
            {
                if (toRecycleBin)
                    FileSystem.DeleteFile(item.Path, UIOption.AllDialogs, RecycleOption.SendToRecycleBin);
                else
                    File.Delete(item.Path);
                if (File.Exists(item.Path)) throw new IOException(L.T("silinmədi"));
            }
        }
    }
}
