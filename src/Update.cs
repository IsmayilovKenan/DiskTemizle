using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace DiskTemizle
{
    public class UpdateInfo
    {
        public Version Version;
        public string Hash;
        public string Notes;
    }

    // Depodaki version.txt: 1-ci setir versiya, 2-ci setir exe-nin SHA256-si, qalani yeniliklerin siyahisi
    public static class Updater
    {
        const string Repo = "IsmayilovKenan/DiskTemizle";

        // raw.githubusercontent "main" unvanini bir nece deqiqe kesde saxlayir,
        // ona gore evvelce son commit soruşulur ve fayllar birbasa oradan goturulur
        static string Base()
        {
            string commit = "main";
            try
            {
                using (WebClient w = Client())
                {
                    w.Headers[HttpRequestHeader.Accept] = "application/vnd.github.sha";
                    string sha = w.DownloadString("https://api.github.com/repos/" + Repo + "/commits/main").Trim();
                    if (sha.Length == 40) commit = sha;
                }
            }
            catch (WebException) { } // API cavab vermese "main" ile davam edilir
            return "https://raw.githubusercontent.com/" + Repo + "/" + commit + "/";
        }

        static WebClient Client()
        {
            ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; // TLS 1.2
            WebClient w = new WebClient();
            w.Encoding = Encoding.UTF8;
            w.Headers[HttpRequestHeader.UserAgent] = "DiskTemizle";
            return w;
        }

        public static UpdateInfo Latest()
        {
            using (WebClient w = Client())
                return Parse(w.DownloadString(Base() + "version.txt?t=" + DateTime.Now.Ticks));
        }

        public static UpdateInfo Parse(string text)
        {
            string[] lines = text.Replace("\r", "").Split(new char[] { '\n' }, 3);
            UpdateInfo u = new UpdateInfo();
            u.Version = new Version(lines[0].Trim().TrimStart('\uFEFF'));
            u.Hash = lines[1].Trim();
            u.Notes = lines.Length > 2 ? lines[2].Trim() : "";
            return u;
        }

        // Yeni exe-ni yukleyir, yoxlayir ve isleyen faylin yerine qoyur
        public static void Apply(UpdateInfo u, string exe)
        {
            string fresh = exe + ".new", old = exe + ".old";
            using (WebClient w = Client())
                w.DownloadFile(Base() + "DiskTemizle.exe?v=" + u.Version, fresh);
            string hash;
            using (SHA256 sha = SHA256.Create())
            using (FileStream f = File.OpenRead(fresh))
                hash = BitConverter.ToString(sha.ComputeHash(f)).Replace("-", "");
            if (!string.Equals(hash, u.Hash, StringComparison.OrdinalIgnoreCase))
            {
                File.Delete(fresh);
                throw new IOException(L.T("Yüklənən fayl zədəlidir. Bir neçə dəqiqə sonra yenidən yoxlayın."));
            }
            if (File.Exists(old)) File.Delete(old);
            File.Move(exe, old); // isleyen exe silinmir, amma adi deyisdirile biler
            try { File.Move(fresh, exe); }
            catch { File.Move(old, exe); throw; }
        }

        // Kohne versiyadan qalan fayli silir (kohne proses hele baglanirsa bir az gozleyir)
        public static void Cleanup(string exe)
        {
            for (int i = 0; i < 10; i++)
            {
                try { if (File.Exists(exe + ".old")) File.Delete(exe + ".old"); return; }
                catch (Exception) { System.Threading.Thread.Sleep(500); }
            }
        }
    }
}
