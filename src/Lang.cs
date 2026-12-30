using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Security;
using System.Text.RegularExpressions;

namespace DiskTemizle
{
    // Dil ve gorunus secimi: %LOCALAPPDATA%\DiskTemizle\ayarlar.txt
    public static class Prefs
    {
        public static string Language = "az"; // az | en | ru
        public static bool Light;

        static string FilePath
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"DiskTemizle\ayarlar.txt"); }
        }

        public static void Load()
        {
            try
            {
                string[] l = File.ReadAllLines(FilePath);
                Language = l[0];
                Light = l[1] == "light";
            }
            catch (Exception) { } // ilk acilis
        }

        public static void Save()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            File.WriteAllLines(FilePath, new string[] { Language, Light ? "light" : "dark" });
        }

        static readonly string[,] Colors = {
            { "#111A2B", "#EEF2F8" }, { "#0C1423", "#FFFFFF" }, { "#1A2538", "#FFFFFF" }, { "#27344B", "#DEE5F0" },
            { "#22304A", "#EAF0FA" }, { "#2A3B59", "#D7E7FB" }, { "#1C283D", "#FFFFFF" }, { "#2C3A54", "#DEE5F0" },
            { "#E8EEF7", "#111827" }, { "#E5E7EB", "#111827" }, { "#D1D5DB", "#374151" }, { "#A9B6CC", "#475569" },
            { "#7C8AA5", "#64748B" }, { "#5B6D8E", "#94A3B8" }, { "#46597A", "#C3CEDF" } };

        public static string Color(string dark)
        {
            if (Light)
                for (int i = 0; i < Colors.GetLength(0); i++)
                    if (Colors[i, 0] == dark) return Colors[i, 1];
            return dark;
        }

        public static string Theme(string xaml)
        {
            if (Light)
                for (int i = 0; i < Colors.GetLength(0); i++) xaml = xaml.Replace(Colors[i, 0], Colors[i, 1]);
            return xaml;
        }
    }

    // Tercume: acar Azerbaycanca metnin ozudur
    public static class L
    {
        static readonly Dictionary<string, string[]> words = new Dictionary<string, string[]>();

        public static string T(string text)
        {
            string key = text.Trim();
            string[] w;
            if (Prefs.Language == "az" || key.Length == 0 || !words.TryGetValue(key, out w)) return text;
            int at = text.IndexOf(key, StringComparison.Ordinal);
            return text.Substring(0, at) + w[Prefs.Language == "ru" ? 1 : 0] + text.Substring(at + key.Length);
        }

        public static string Xaml(string xaml)
        {
            return Regex.Replace(xaml, "(Text|Content|Title)='([^'{]+)'", delegate(Match m)
            {
                string value = WebUtility.HtmlDecode(m.Groups[2].Value);
                return m.Groups[1].Value + "='" + SecurityElement.Escape(T(value)) + "'";
            });
        }

        static void A(string az, string en, string ru) { words[az.Trim()] = new string[] { en, ru }; }

        static L()
        {
            A("Diski yoxla", "Scan disk", "Проверить диск");
            A("Axtarışa başlamaq üçün \"Diski yoxla\" düyməsini basın", "Press \"Scan disk\" to start", "Нажмите «Проверить диск», чтобы начать");
            A("Axtarılacaq disk:", "Disk to scan:", "Какой диск:");
            A("Axtarılacaq disk", "Disk to scan", "Выбор диска");
            A("Hansı diskin axtarılacağını seçin, sonra ”Diski yoxla” basın.", "Choose which disk to scan, then press “Scan disk”.", "Выберите диск и нажмите «Проверить диск».");
            A("Qovluqlar", "Folders", "Папки");
            A("Qovluqlar bölməsi", "Folders page", "Раздел «Папки»");
            A("Disk seçin:", "Choose a disk:", "Выберите диск:");
            A("Yuxarı qovluq", "Up one folder", "На уровень выше");
            A("Yuxarıdan disk seçin", "Choose a disk above", "Выберите диск выше");
            A("İçinə bax", "Open", "Открыть");
            A("Fayl", "File", "Файл");
            A("sistem qovluğu, silinmir", "system folder, cannot be deleted", "системная папка, не удаляется");
            A("Qovluqlar oxunur...", "Reading folders...", "Чтение папок...");
            A("Seçilənlər səbətə atılacaq. Qovluq içindəki hər şeylə birlikdə gedir.", "Selected items go to the Recycle Bin. A folder goes with everything inside it.", "Выбранное попадёт в корзину. Папка удаляется со всем содержимым.");
            A("DİQQƏT: seçilənlər həmişəlik silinəcək! Qovluq içindəki hər şeylə birlikdə gedir.", "WARNING: selected items will be deleted permanently! A folder goes with everything inside it.", "ВНИМАНИЕ: выбранное удалится навсегда! Папка удаляется со всем содержимым.");
            A("Diski seçin: qovluqlar ölçüsünə görə düzülür. Qovluğu bütöv işarələyin, ya da içinə girib ayrı faylları seçin.", "Pick a disk: folders are sorted by size. Check a whole folder, or open it and pick single files.", "Выберите диск: папки отсортированы по размеру. Отметьте папку целиком или откройте её и выберите файлы.");
            A("1. Disk seçin", "1. Choose a disk", "1. Выберите диск");
            A("2. Nəyi göstərim", "2. What to show", "2. Что показать");
            A("Bütün qovluqlar", "All folders", "Все папки");
            A("Diski açın", "Open a disk", "Откройте диск");
            A("Bütün disklər", "All disks", "Все диски");
            A("Disk Təmizləyici", "Disk Cleaner", "Очистка диска");
            A("Təmizləmə", "Cleanup", "Очистка");
            A("Proqramlar", "Programs", "Программы");
            A("Ayarlar", "Settings", "Настройки");
            A("Kömək", "Help", "Помощь");
            A("Dil", "Language", "Язык");
            A("Görünüş", "Theme", "Тема");
            A("Tünd", "Dark", "Тёмная");
            A("Açıq", "Light", "Светлая");
            A("Yeni versiyanı quraşdır", "Install new version", "Установить обновление");
            A("Administrator kimi aç", "Run as administrator", "От администратора");
            A("Diski yenidən yoxla", "Scan again", "Проверить снова");
            A("Axtarışı dayandır", "Stop scanning", "Остановить поиск");
            A("Disk təmizləmə", "Disk cleanup", "Очистка диска");
            A("Minimum fayl ölçüsü:", "Minimum file size:", "Мин. размер файла:");
            A("Hamısı", "All", "Все");
            A("Lazımsız fayllar", "Junk files", "Мусор");
            A("Böyük fayllar", "Large files", "Большие файлы");
            A("Diqqətli olun", "Be careful", "Осторожно");
            A("Diqqətli olun ·", "Careful ·", "Осторожно ·");
            A("Silmək olar", "Safe to delete", "Можно удалить");
            A("Silinənlər əvvəlcə səbətə getsin", "Move to Recycle Bin first", "Сначала в корзину");
            A("İşarələnənləri sil", "Delete checked", "Удалить отмеченное");
            A("İşarələnənləri sil (", "Delete checked (", "Удалить отмеченное (");
            A("Lazımsız faylları işarələ", "Check junk files", "Отметить мусор");
            A("İşarələri götür", "Uncheck all", "Снять отметки");
            A("Faylın yerini aç", "Open file location", "Показать в папке");
            A("Axtar:", "Search:", "Поиск:");
            A("Siyahını təzələ", "Refresh list", "Обновить список");
            A("Windows-da aç", "Open in Windows", "Открыть в Windows");
            A("Proqramın qovluğunu aç", "Open program folder", "Папка программы");
            A("Proqramı sil", "Uninstall", "Удалить программу");
            A("Yeni versiyanı yoxla", "Check for updates", "Проверить обновления");
            A("Proqram hər açılanda internet varsa yeni versiyanı yoxlayır.", "The app checks for a new version every time it starts.", "Программа проверяет обновления при каждом запуске.");
            A("Ləğv et", "Cancel", "Отмена");
            A("Bəli, sil", "Yes, delete", "Да, удалить");
            A("Bağla", "Close", "Закрыть");

            A("Kömək: hansı düymə nə edir", "Help: what each button does", "Помощь: что делает каждая кнопка");
            A("Təmizləmə bölməsi", "Cleanup page", "Раздел «Очистка»");
            A("Diskləri təzədən axtarır. Axtarış gedəndə ”Axtarışı dayandır” olur.", "Scans the disks again. While scanning it becomes “Stop scanning”.", "Заново проверяет диски. Во время поиска превращается в «Остановить поиск».");
            A("Proqramı Windows icazəsi ilə açır. ”(administrator)” yazılan faylları yalnız belə silmək olur.", "Restarts the app with Windows permission. Items marked “(administrator)” can only be deleted this way.", "Открывает программу с правами Windows. Пункты с пометкой «(администратор)» удаляются только так.");
            A("Siyahıda yalnız bu ölçüdən böyük fayllar görünür.", "Only files larger than this are listed.", "В списке только файлы больше этого размера.");
            A("Silinməsi təhlükəsiz olan fayllara və zibil səbətinə işarə qoyur. Özü heç nə silmir.", "Checks files that are safe to delete and the Recycle Bin. Deletes nothing by itself.", "Отмечает безопасные для удаления файлы и корзину. Сама ничего не удаляет.");
            A("Bütün işarələri ləğv edir.", "Removes all check marks.", "Снимает все отметки.");
            A("Siyahıda kliklədiyiniz faylın olduğu qovluğu açır.", "Opens the folder of the file you clicked in the list.", "Открывает папку выбранного в списке файла.");
            A("İşarə qoyduqlarınızı silir. Əvvəlcə sizdən soruşur.", "Deletes what you checked. Asks you first.", "Удаляет отмеченное. Сначала спрашивает.");
            A("İşarəlidirsə, böyük faylları səbətdən geri qaytarmaq olar. Yer isə səbət boşaldılandan sonra açılır.", "If checked, large files can be restored from the Recycle Bin. Space is freed once the bin is emptied.", "Если включено, большие файлы можно вернуть из корзины. Место освободится после её очистки.");
            A("Proqramlar bölməsi", "Programs page", "Раздел «Программы»");
            A("Seçdiyiniz proqramın öz silicisini açır. Silinəndən sonra qalıqları axtarır.", "Runs the uninstaller of the selected program, then looks for leftovers.", "Запускает деинсталлятор выбранной программы, затем ищет остатки.");
            A("Qalıqlar pəncərəsi", "Leftovers window", "Окно остатков");
            A("Proqramdan qalan qovluq, qısayol və qeydləri göstərir. Yalnız işarəlilər silinir. Tanımadığınıza toxunmayın.", "Shows folders, shortcuts and registry entries left behind. Only checked ones are deleted. Leave what you do not recognise.", "Показывает оставшиеся папки, ярлыки и записи реестра. Удаляются только отмеченные. Незнакомое не трогайте.");
            A("Proqramın quraşdırıldığı qovluğu açır.", "Opens the folder where the program is installed.", "Открывает папку установки программы.");
            A("Proqramların siyahısını yenidən oxuyur.", "Reads the list of programs again.", "Заново читает список программ.");
            A("Windows-un öz proqram siyahısını açır.", "Opens the Windows list of installed apps.", "Открывает список программ Windows.");
            A("Yeni versiya", "Updates", "Обновления");
            A("İnternetdən yeni versiya olub-olmadığına baxır. Proqram açılanda bunu özü də edir.", "Checks online for a new version. The app also does this at startup.", "Проверяет, есть ли новая версия. Это происходит и при запуске.");
            A("Yalnız yeni versiya olanda görünür. Yükləyir və proqramı yenidən açır.", "Appears only when there is a new version. Downloads it and restarts the app.", "Появляется только при новой версии. Скачивает и перезапускает программу.");
            A("Dil və görünüş", "Language and theme", "Язык и тема");
            A("Ayarlar bölməsindən dili və tünd və ya açıq görünüşü seçin. Proqram yenidən açılacaq.", "Choose the language and dark or light theme in Settings. The app restarts.", "Язык и тёмная или светлая тема выбираются в настройках. Программа перезапустится.");

            A("Zibil səbəti (", "Recycle Bin (", "Корзина (");
            A("Zibil səbəti", "Recycle Bin", "Корзина");
            A("Axtarılır...", "Scanning...", "Поиск...");
            A("nəticə", "items", "найдено");
            A("nəticə,", "items,", "найдено,");
            A("Disk", "Disk", "Диск");
            A("boş", "free", "свободно");
            A("Cəmi", "Total", "Всего");
            A("% dolu", "% used", "% занято");
            A("Axtarış dayandırıldı", "Scan stopped", "Поиск остановлен");
            A("Hazırdır", "Done", "Готово");
            A("Xəta", "Error", "Ошибка");
            A("Heç nə seçilməyib", "Nothing selected", "Ничего не выбрано");
            A("Silmək istədiyiniz sətirləri işarələyin.", "Check the rows you want to delete.", "Отметьте строки для удаления.");
            A("Zibil və səbət həmişəlik silinəcək.", "Junk and Recycle Bin contents will be deleted permanently.", "Мусор и корзина удаляются навсегда.");
            A("Böyük fayllar səbətə atılacaq.", "Large files will go to the Recycle Bin.", "Большие файлы попадут в корзину.");
            A("DİQQƏT: böyük fayllar həmişəlik silinəcək!", "WARNING: large files will be deleted permanently!", "ВНИМАНИЕ: большие файлы удалятся навсегда!");
            A("sətir silinsin? (", "items to delete? (", "удалить? (");
            A("Silinir...", "Deleting...", "Удаление...");
            A("sətir silindi.", "items deleted.", "удалено.");
            A("Səbətə atılanlar hələ yer tutur. Yer açmaq üçün 'Diski yenidən yoxla' basıb 'Zibil səbəti'ni silin.", "Files in the Recycle Bin still use space. To free it, press 'Scan again' and delete 'Recycle Bin'.", "Файлы в корзине ещё занимают место. Нажмите «Проверить снова» и удалите «Корзину».");
            A("Silinməyənlər:", "Not deleted:", "Не удалено:");
            A("Bitdi", "Finished", "Готово");
            A("Sətir seçilməyib", "No row selected", "Строка не выбрана");
            A("Əvvəlcə siyahıda bir sətrin üstünə klikləyin.", "Click a row in the list first.", "Сначала щёлкните строку в списке.");

            A("Versiya", "Version", "Версия");
            A("Proqramlar oxunur...", "Reading programs...", "Чтение программ...");
            A("proqram", "programs", "программ");
            A("Silmək istədiyiniz proqramı seçin", "Select a program to uninstall", "Выберите программу для удаления");
            A("silinsin?", "— uninstall?", "— удалить?");
            A("Proqramın öz silmə pəncərəsi açılacaq. Silinəndən sonra qalıqlar axtarılacaq.", "The program's own uninstaller will open. Leftovers are searched afterwards.", "Откроется деинсталлятор программы. Затем будут найдены остатки.");
            A("Silici açılmadı", "Could not start the uninstaller", "Не удалось запустить деинсталлятор");
            A("silinir...", "is being uninstalled...", "удаляется...");
            A("Qalıqlar axtarılır...", "Searching for leftovers...", "Поиск остатков...");
            A("Silindi", "Uninstalled", "Удалено");
            A("silindi, qalıq tapılmadı.", "was removed, no leftovers found.", "удалена, остатков нет.");
            A(": qalıqlar tapıldı (", ": leftovers found (", ": найдены остатки (");
            A("İşarəli olanlar silinəcək. Qovluqlar səbətə gedir, registr qeydlərinin ehtiyat nüsxəsi saxlanılır. Tanımadığınıza işarə qoymayın.", "Checked items will be deleted. Folders go to the Recycle Bin, registry entries are backed up. Do not check what you do not recognise.", "Удалятся отмеченные. Папки попадут в корзину, записи реестра сохраняются в копию. Незнакомое не отмечайте.");
            A("Qalıqlar silinir...", "Removing leftovers...", "Удаление остатков...");
            A("qalıq silindi.", "leftovers removed.", "остатков удалено.");
            A("Yoxlanılır...", "Checking...", "Проверка...");
            A("Yoxlamaq alınmadı", "Could not check", "Не удалось проверить");
            A("İnternet bağlantısını yoxlayın.", "Check your internet connection.", "Проверьте подключение к интернету.");
            A("Yeni versiya var:", "New version:", "Новая версия:");
            A("Ən yeni versiyadır", "Up to date", "Последняя версия");
            A("Yeniləmə yoxdur", "No updates", "Обновлений нет");
            A("Sizdə ən yeni versiyadır.", "You have the latest version.", "У вас последняя версия.");
            A("Gözləyin", "Please wait", "Подождите");
            A("Əvvəlcə silmə bitsin.", "Wait for deleting to finish.", "Дождитесь окончания удаления.");
            A("Proqram yüklənəcək və yenidən açılacaq.", "The app will download the update and restart.", "Программа загрузит обновление и перезапустится.");
            A("Yenilə", "Update", "Обновить");
            A("Yüklənir...", "Downloading...", "Загрузка...");
            A("Yeniləmə alınmadı", "Update failed", "Обновление не удалось");
            A("Yüklənən fayl zədəlidir. Bir neçə dəqiqə sonra yenidən yoxlayın.", "The downloaded file is damaged. Try again in a few minutes.", "Загруженный файл повреждён. Повторите через несколько минут.");

            A("Müvəqqəti fayllar", "Temporary files", "Временные файлы");
            A("Windows müvəqqəti faylları (administrator)", "Windows temporary files (administrator)", "Временные файлы Windows (администратор)");
            A("Köhnə Windows yeniləmələri (administrator)", "Old Windows updates (administrator)", "Старые обновления Windows (администратор)");
            A("Proqram çökmə hesabatları", "Crash reports", "Отчёты о сбоях");
            A("npm keşi", "npm cache", "Кэш npm");
            A("pip keşi", "pip cache", "Кэш pip");
            A("keşi (", "cache (", "кэш (");
            A("kod keşi (", "code cache (", "кэш кода (");
            A("Proqram məlumatı", "App data", "Данные программ");
            A("Virtual disk", "Virtual disk", "Виртуальный диск");
            A("Yükləmələr", "Downloads", "Загрузки");
            A("Video", "Video", "Видео");
            A("Arxiv / disk obrazı", "Archive / disk image", "Архив / образ диска");
            A("Proqram faylı", "Program file", "Файл программы");
            A("Digər böyük fayl", "Other large file", "Другой большой файл");
            A("silinmədi", "not deleted", "не удалено");
            A("Qovluq", "Folder", "Папка");
            A("Qısayol", "Shortcut", "Ярлык");
            A("Registr", "Registry", "Реестр");
            A("proqramın faylları", "program files", "файлы программы");
            A("ayarlar və şəxsi məlumat ola bilər", "may contain settings and personal data", "могут быть настройки и личные данные");
            A("qısayol", "shortcut", "ярлык");
            A("Start menyusu qovluğu", "Start menu folder", "папка меню «Пуск»");
            A("Windows-dakı ayar qeydi", "Windows settings entry", "запись настроек Windows");
            A("ehtiyat nüsxə alınmadı, silinmədi", "backup failed, not deleted", "копия не создана, не удалено");
            A("icazə yoxdur (administrator kimi açın)", "no permission (run as administrator)", "нет прав (запустите от администратора)");
        }
    }
}
