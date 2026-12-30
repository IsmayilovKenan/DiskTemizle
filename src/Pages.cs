using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;

namespace DiskTemizle
{
    // Sol menyu, "Proqramlar" bolmesi ve yeniləmə
    public partial class App
    {
        List<Prog> programs;
        bool loadingPrograms, updating;
        UpdateInfo update;

        static Version Current { get { return Assembly.GetExecutingAssembly().GetName().Version; } }
        static string ExePath { get { return Assembly.GetExecutingAssembly().Location; } }

        void SetupPages()
        {
            foreach (string n in new string[] { "NavClean", "NavApps", "NavAbout" })
                Get<RadioButton>(n).Checked += delegate { ShowPage(); };
            Get<TextBox>("Search").TextChanged += delegate { FilterPrograms(); };
            Get<ListBox>("Programs").SelectionChanged += delegate { ShowSelected(); };
            Click("Uninstall", AskUninstall);
            Click("Reload", LoadPrograms);
            Click("Folder", delegate
            {
                Prog p = Get<ListBox>("Programs").SelectedItem as Prog;
                if (p != null) Process.Start("explorer.exe", "\"" + p.Location.Trim('"') + "\"");
            });
            Click("WinApps", delegate { Process.Start("ms-settings:appsfeatures"); });
            Click("Check", delegate { CheckUpdate(true); });
            Click("Update", AskUpdate);
            string v = Current.ToString(3);
            Get<TextBlock>("SideVersion").Text = "Versiya " + v;
            Get<TextBlock>("AboutVersion").Text = "Versiya " + v;
            ShowSelected();
        }

        void ShowPage()
        {
            bool apps = Get<RadioButton>("NavApps").IsChecked == true;
            bool about = Get<RadioButton>("NavAbout").IsChecked == true;
            Get<Grid>("CleanPage").Visibility = apps || about ? Visibility.Collapsed : Visibility.Visible;
            Get<Grid>("AppsPage").Visibility = apps ? Visibility.Visible : Visibility.Collapsed;
            Get<StackPanel>("AboutPage").Visibility = about ? Visibility.Visible : Visibility.Collapsed;
            if (apps && programs == null) LoadPrograms();
        }

        void LoadPrograms()
        {
            if (loadingPrograms) return;
            loadingPrograms = true;
            Get<TextBlock>("AppsStatus").Text = "Proqramlar oxunur...";
            List<Prog> result = null;
            Background(delegate { result = Installed.All(); }, delegate
            {
                loadingPrograms = false;
                programs = result ?? new List<Prog>();
                FilterPrograms();
                if (shot != null && page == "apps") SaveShot();
            });
        }

        void FilterPrograms()
        {
            if (programs == null) return;
            string q = Get<TextBox>("Search").Text.Trim();
            List<Prog> shown = programs.FindAll(delegate(Prog p) { return p.Name.IndexOf(q, StringComparison.CurrentCultureIgnoreCase) >= 0; });
            Get<ListBox>("Programs").ItemsSource = shown;
            Get<TextBlock>("AppsStatus").Text = shown.Count + " proqram";
            ShowSelected();
        }

        void ShowSelected()
        {
            Prog p = Get<ListBox>("Programs").SelectedItem as Prog;
            Get<TextBlock>("SelName").Text = p == null ? "Silmək istədiyiniz proqramı seçin" : p.Name;
            Get<TextBlock>("SelInfo").Text = p == null ? "" : string.Join("  ·  ", new List<string>(new string[] { p.Publisher, p.Version, p.Size }).FindAll(delegate(string s) { return !string.IsNullOrEmpty(s); }).ToArray());
            Get<Button>("Uninstall").IsEnabled = p != null;
            Get<Button>("Folder").IsEnabled = p != null && !string.IsNullOrEmpty(p.Location);
        }

        void AskUninstall()
        {
            Prog p = Get<ListBox>("Programs").SelectedItem as Prog;
            if (p == null) return;
            Dialog(p.Name + " silinsin?", "Proqramın öz silmə pəncərəsi açılacaq. Silmə bitəndən sonra siyahı yenilənəcək.", "Bəli, sil", delegate
            {
                Process started = null;
                try { started = Installed.Uninstall(p); }
                catch (Win32Exception ex) { Message("Silici açılmadı", ex.Message); return; }
                Get<TextBlock>("AppsStatus").Text = p.Name + " silinir...";
                Background(delegate { if (started != null) started.WaitForExit(); }, delegate { LoadPrograms(); ShowDisks(); });
            });
        }

        // manual = istifadeci duymeye basib, netice pencerede gosterilir
        void CheckUpdate(bool manual)
        {
            TextBlock state = Get<TextBlock>("UpdateState");
            state.Text = "Yoxlanılır...";
            UpdateInfo latest = null;
            string error = null;
            Background(delegate
            {
                try { latest = Updater.Latest(); }
                catch (Exception ex) { error = ex.Message; }
            }, delegate
            {
                if (error != null)
                {
                    state.Text = "Yoxlamaq alınmadı";
                    if (manual) Message("Yoxlamaq alınmadı", "İnternet bağlantısını yoxlayın.\n\n" + error);
                    return;
                }
                bool newer = latest.Version > new Version(Current.ToString(3));
                update = newer ? latest : null;
                state.Text = newer ? "Yeni versiya var: " + latest.Version : "Ən yeni versiyadır";
                Get<Button>("Update").Visibility = newer ? Visibility.Visible : Visibility.Collapsed;
                if (manual && !newer) Message("Yeniləmə yoxdur", "Sizdə ən yeni versiyadır.");
                else if (manual) AskUpdate();
            });
        }

        void AskUpdate()
        {
            if (update == null || updating) return;
            if (deleting) { Message("Gözləyin", "Əvvəlcə silmə bitsin."); return; }
            UpdateInfo u = update;
            Dialog("Yeni versiya " + u.Version, u.Notes + "\n\nProqram yüklənəcək və yenidən açılacaq.", "Yenilə", delegate
            {
                updating = true;
                Get<TextBlock>("UpdateState").Text = "Yüklənir...";
                Get<Button>("Update").IsEnabled = false;
                string error = null;
                Background(delegate
                {
                    try { Updater.Apply(u, ExePath); }
                    catch (Exception ex) { error = ex.Message; }
                }, delegate
                {
                    updating = false;
                    Get<Button>("Update").IsEnabled = true;
                    if (error != null)
                    {
                        Get<TextBlock>("UpdateState").Text = "Yeniləmə alınmadı";
                        Message("Yeniləmə alınmadı", error);
                        return;
                    }
                    Process.Start(ExePath);
                    win.Close();
                });
            });
        }
    }
}
