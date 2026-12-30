using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Microsoft.VisualBasic.FileIO;

namespace DiskTemizle
{
    public class Node
    {
        public string Path;
        public long Bytes;
        public bool IsDir, Locked, IsChecked;
        public Action<Node> Changed;

        public string Name { get { return System.IO.Path.GetFileName(Path); } }
        public string Size { get { return App.Format(Bytes); } }
        public string Glyph { get { return IsDir ? "\uE8B7" : "\uE7C3"; } }
        public string Note { get { return Locked ? L.T("sistem qovluğu, silinmir") : IsDir ? L.T("Qovluq") : L.T("Fayl"); } }
        public bool CanCheck { get { return !Locked; } }
        public Visibility OpenVisible { get { return IsDir ? Visibility.Visible : Visibility.Hidden; } }
        public bool Checked
        {
            get { return IsChecked; }
            set { IsChecked = value; if (Changed != null) Changed(this); }
        }
    }

    // Qovluq agaci: olculer bir defe hesablanir, sonra gezmek derhal olur
    public class Tree
    {
        public volatile bool Cancel;
        public volatile int Count;
        readonly Dictionary<string, long> sizes = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);

        public void Scan(string root)
        {
            List<string> order = new List<string>();
            Stack<string> stack = new Stack<string>();
            stack.Push(root);
            while (stack.Count > 0 && !Cancel)
            {
                string dir = stack.Pop();
                order.Add(dir);
                Count = order.Count;
                long own = 0;
                try
                {
                    foreach (FileSystemInfo e in new DirectoryInfo(dir).GetFileSystemInfos())
                    {
                        FileInfo f = e as FileInfo;
                        if (f != null) own += f.Length;
                        else if ((e.Attributes & FileAttributes.ReparsePoint) == 0) stack.Push(e.FullName);
                    }
                }
                catch (Exception) { } // icaze yoxdur
                sizes[dir] = own;
            }
            // alt qovluqlar siyahida valideynden sonra gelir: sondan evvele toplanir
            for (int i = order.Count - 1; i > 0; i--)
            {
                string parent = System.IO.Path.GetDirectoryName(order[i]);
                if (parent != null && sizes.ContainsKey(parent)) sizes[parent] += sizes[order[i]];
            }
        }

        public long SizeOf(string dir) { long s; return sizes.TryGetValue(dir, out s) ? s : 0; }

        public List<Node> List(string dir)
        {
            List<Node> list = new List<Node>();
            try
            {
                foreach (FileSystemInfo e in new DirectoryInfo(dir).GetFileSystemInfos())
                {
                    if ((e.Attributes & FileAttributes.ReparsePoint) != 0 && e is DirectoryInfo) continue;
                    FileInfo f = e as FileInfo;
                    Node n = new Node();
                    n.Path = e.FullName;
                    n.IsDir = f == null;
                    n.Bytes = f == null ? SizeOf(e.FullName) : f.Length;
                    n.Locked = Locked(e.FullName);
                    list.Add(n);
                }
            }
            catch (Exception) { }
            list.Sort(delegate(Node a, Node b) { return b.Bytes.CompareTo(a.Bytes); });
            return list;
        }

        public void Removed(string path, long bytes)
        {
            for (string p = System.IO.Path.GetDirectoryName(path); p != null; p = System.IO.Path.GetDirectoryName(p))
                if (sizes.ContainsKey(p)) sizes[p] -= bytes;
        }

        static bool Inside(string path, string parent)
        {
            return parent.Length > 0 && (path.TrimEnd('\\') + "\\").StartsWith(parent.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase);
        }

        // Windows ve proqramlarin qovluqlari, elece de esas istifadeci qovluqlarinin ozu silinmir
        public static bool Locked(string path)
        {
            string full = path.TrimEnd('\\');
            string root = System.IO.Path.GetPathRoot(path);
            if (string.Equals(full, root.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)) return true;
            foreach (string n in new string[] { "Windows", "Program Files", "Program Files (x86)", "ProgramData", "$Recycle.Bin", "System Volume Information", "Recovery", "Boot", "EFI", "pagefile.sys", "hiberfil.sys", "swapfile.sys", "bootmgr" })
                if (Inside(full, System.IO.Path.Combine(root, n))) return true;
            foreach (Environment.SpecialFolder f in Enum.GetValues(typeof(Environment.SpecialFolder)))
            {
                string special = Environment.GetFolderPath(f);
                if (special.Length > 0 && Inside(special, full)) return true; // ozu ve ya valideyni
            }
            return false;
        }

        public static void Delete(Node n, bool toBin)
        {
            if (Locked(n.Path)) throw new IOException(L.T("sistem qovluğu, silinmir"));
            if (n.IsDir)
            {
                if (toBin) FileSystem.DeleteDirectory(n.Path, UIOption.AllDialogs, RecycleOption.SendToRecycleBin);
                else Directory.Delete(n.Path, true);
                if (Directory.Exists(n.Path)) throw new IOException(L.T("silinmədi"));
            }
            else
            {
                if (toBin) FileSystem.DeleteFile(n.Path, UIOption.AllDialogs, RecycleOption.SendToRecycleBin);
                else File.Delete(n.Path);
                if (File.Exists(n.Path)) throw new IOException(L.T("silinmədi"));
            }
        }
    }

    public partial class App
    {
        Tree tree;
        string folder;
        bool readingTree;
        readonly Dictionary<string, Node> marked = new Dictionary<string, Node>(StringComparer.OrdinalIgnoreCase);

        void SetupFolders()
        {
            foreach (DriveInfo d in Scanner.Drives())
            {
                string root = d.RootDirectory.FullName;
                Button b = new Button();
                b.Content = root.TrimEnd('\\');
                b.Click += delegate { OpenDrive(root); };
                Get<StackPanel>("FolderDrives").Children.Add(b);
            }
            Click("FolderUp", delegate
            {
                string parent = folder == null ? null : System.IO.Path.GetDirectoryName(folder);
                if (parent != null) ShowFolder(parent);
            });
            Click("FolderExplore", delegate
            {
                if (folder != null) System.Diagnostics.Process.Start("explorer.exe", "\"" + folder + "\"");
            });
            Click("FolderDelete", AskDeleteMarked);
            ListBox list = Get<ListBox>("FolderList");
            list.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler(delegate(object s, RoutedEventArgs e)
            {
                Button b = e.OriginalSource as Button;
                if (b != null && b.Tag is Node) ShowFolder(((Node)b.Tag).Path);
            }));
            list.MouseDoubleClick += delegate
            {
                Node n = list.SelectedItem as Node;
                if (n != null && n.IsDir) ShowFolder(n.Path);
            };
            UpdateMarked();
        }

        void OpenDrive(string root)
        {
            if (readingTree || deleting) return;
            readingTree = true;
            Tree t = new Tree();
            tree = t;
            folder = null;
            marked.Clear();
            UpdateMarked();
            Get<ListBox>("FolderList").ItemsSource = null;
            Get<StackPanel>("FolderDrives").IsEnabled = false;
            System.Windows.Threading.DispatcherTimer progress = new System.Windows.Threading.DispatcherTimer();
            progress.Interval = TimeSpan.FromMilliseconds(250);
            progress.Tick += delegate { Get<TextBlock>("FolderPath").Text = L.T("Qovluqlar oxunur...") + " " + t.Count; };
            progress.Start();
            Background(delegate { t.Scan(root); }, delegate
            {
                progress.Stop();
                readingTree = false;
                Get<StackPanel>("FolderDrives").IsEnabled = true;
                ShowFolder(root);
                if (shot != null && page == "folders") SaveShot();
            });
        }

        void ShowFolder(string dir)
        {
            folder = dir;
            List<Node> list = tree.List(dir);
            foreach (Node n in list)
            {
                n.IsChecked = marked.ContainsKey(n.Path);
                n.Changed = delegate(Node x)
                {
                    if (x.IsChecked) marked[x.Path] = x; else marked.Remove(x.Path);
                    UpdateMarked();
                };
            }
            Get<ListBox>("FolderList").ItemsSource = list;
            Get<TextBlock>("FolderPath").Text = dir + "   ·   " + Format(tree.SizeOf(dir));
        }

        // isarelenmis qovlugun icindekiler ayrica sayilmir
        List<Node> Marked()
        {
            List<Node> result = new List<Node>();
            foreach (Node n in marked.Values)
            {
                bool covered = false;
                for (string p = System.IO.Path.GetDirectoryName(n.Path); p != null && !covered; p = System.IO.Path.GetDirectoryName(p))
                    covered = marked.ContainsKey(p);
                if (!covered) result.Add(n);
            }
            return result;
        }

        void UpdateMarked()
        {
            List<Node> sel = Marked();
            long sum = 0; foreach (Node n in sel) sum += n.Bytes;
            Get<Button>("FolderDelete").Content = sel.Count == 0 ? L.T("İşarələnənləri sil") : L.T("İşarələnənləri sil (") + sel.Count + ") · " + Format(sum);
        }

        void AskDeleteMarked()
        {
            List<Node> sel = Marked();
            if (sel.Count == 0) { Message(L.T("Heç nə seçilməyib"), L.T("Silmək istədiyiniz sətirləri işarələyin.")); return; }
            bool toBin = Get<CheckBox>("FolderToBin").IsChecked == true;
            long sum = 0; string names = "";
            foreach (Node n in sel)
            {
                sum += n.Bytes;
                names += "\n• " + n.Path + (n.IsDir ? "\\  " : "  ") + "(" + n.Size + ")";
            }
            string text = toBin ? L.T("Seçilənlər səbətə atılacaq. Qovluq içindəki hər şeylə birlikdə gedir.") : L.T("DİQQƏT: seçilənlər həmişəlik silinəcək! Qovluq içindəki hər şeylə birlikdə gedir.");
            Dialog(sel.Count + L.T(" sətir silinsin? (") + Format(sum) + ")", text + "\n" + names, delegate { DeleteMarked(sel, toBin); });
        }

        void DeleteMarked(List<Node> sel, bool toBin)
        {
            deleting = true;
            Get<Grid>("FoldersPage").IsEnabled = false;
            Get<TextBlock>("FolderPath").Text = L.T("Silinir...");
            List<Node> gone = new List<Node>();
            List<string> failed = new List<string>();
            Background(delegate
            {
                foreach (Node n in sel)
                {
                    try { Tree.Delete(n, toBin); gone.Add(n); }
                    catch (Exception ex) { failed.Add(n.Path + " : " + ex.Message); }
                }
            }, delegate
            {
                deleting = false;
                Get<Grid>("FoldersPage").IsEnabled = true;
                foreach (Node n in gone) tree.Removed(n.Path, n.Bytes);
                marked.Clear();
                UpdateMarked();
                // icinde oldugumuz qovluq silinibse yuxari qalxilir
                string dir = folder;
                while (!Directory.Exists(dir)) dir = System.IO.Path.GetDirectoryName(dir);
                ShowFolder(dir);
                ShowDisks();
                Message(L.T("Bitdi"), gone.Count + L.T(" sətir silindi.") + (failed.Count > 0 ? L.T("\n\nSilinməyənlər:\n") + string.Join("\n", failed.ToArray()) : ""));
            });
        }
    }
}
