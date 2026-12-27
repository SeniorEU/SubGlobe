using System.Runtime.InteropServices;

namespace SubtytryUA;

/// <summary>Усі написи програми трьома мовами. У списках: англійська, чеська, українська; аргументи P: українська, англійська, чеська.</summary>
public static class Texts
{
    public static readonly (string Code, string Name)[] All = [("en", "English"), ("cs", "Čeština"), ("uk", "Українська")];

    public static string Current { get; private set; } = "uk";
    public static event Action? Changed;

    public static void Use(string code)
    {
        if (All.All(l => l.Code != code)) code = "en";
        if (code == Current) return;
        Current = code;
        Changed?.Invoke();
    }

    /// <summary>Мова Windows, якщо програма її має, інакше англійська.</summary>
    public static string System()
    {
        // CultureInfo тут не допоможе: програма зібрана з InvariantGlobalization.
        var primary = OperatingSystem.IsWindows() ? GetUserDefaultUILanguage() & 0x3FF : 0;
        return primary switch { 0x22 => "uk", 0x05 => "cs", _ => "en" };
    }

    [DllImport("kernel32.dll")]
    static extern ushort GetUserDefaultUILanguage();

    static string P(string uk, string en, string cs) => Current switch { "uk" => uk, "cs" => cs, _ => en };

    public const string Title = "SubGlobe";

    // Вікно субтитрів
    public static string Pause => P("Пауза", "Pause", "Pozastavit");
    public static string Paused => P("Пауза", "Paused", "Pozastaveno");
    public static string Resume => P("Продовжити", "Resume", "Pokračovat");
    public static string Settings => P("Налаштування", "Settings", "Nastavení");
    public static string ToTray => P("Згорнути в трей", "Hide to tray", "Skrýt do oznamovací oblasti");
    public static string CloseApp => P("Закрити програму", "Close the app", "Ukončit aplikaci");
    public static string Listening => P("слухаю звук комп'ютера", "listening to computer audio", "poslouchám zvuk počítače");
    public static string Behind(double s) => P($"процесор не встигає, відставання {s:0} с",
        $"the processor can't keep up, {s:0} s behind", $"procesor nestíhá, zpoždění {s:0} s");
    public static string NeedAllModels => P("Потрібно один раз завантажити моделі (до 600 МБ). Далі інтернет не потрібен.",
        "Models must be downloaded once (up to 600 MB). After that no internet is needed.",
        "Je třeba jednou stáhnout modely (až 600 MB). Potom už internet není potřeba.");
    public static string NeedPair => P("Для цих мов потрібно один раз завантажити модель перекладу (30–80 МБ).",
        "These languages need a translation model, downloaded once (30–80 MB).",
        "Pro tyto jazyky je třeba jednou stáhnout překladový model (30–80 MB).");
    public static string Download => P("Завантажити", "Download", "Stáhnout");
    public static string LoadingModels => P("Завантажую моделі в пам'ять…", "Loading models into memory…", "Načítám modely do paměti…");
    public static string Error(string e) => P("Помилка: ", "Error: ", "Chyba: ") + e;
    public static string TryAgain => P("Спробувати ще раз", "Try again", "Zkusit znovu");

    // Трей
    public static string TurnOn => P("Увімкнути субтитри", "Turn subtitles on", "Zapnout titulky");
    public static string TurnOff => P("Вимкнути субтитри", "Turn subtitles off", "Vypnout titulky");
    public static string ShowWindow => P("Показати вікно", "Show window", "Zobrazit okno");
    public static string Exit => P("Вийти", "Exit", "Ukončit");
    public static string TipOn => Title + P(": увімкнено", ": on", ": zapnuto");
    public static string TipOff => Title + P(": вимкнено", ": off", ": vypnuto");

    // Налаштування
    public static string AppLanguage => P("Мова програми", "App language", "Jazyk aplikace");
    public static string Spoken => P("Якою мовою говорять", "Spoken language", "Jakým jazykem se mluví");
    public static string TranslateTo => P("Мова субтитрів", "Subtitle language", "Jazyk titulků");
    public static string AudioSource => P("Звідки брати звук", "Audio source", "Zdroj zvuku");
    public static string AutoDevice => P("Автоматично (рекомендовано)", "Automatic (recommended)", "Automaticky (doporučeno)");
    public static string Microphone => P("Слухати також мікрофон", "Also listen to the microphone", "Poslouchat také mikrofon");
    public static string TextSize => P("Розмір тексту", "Text size", "Velikost textu");
    public static string Background => P("Непрозорість фону", "Background opacity", "Neprůhlednost pozadí");
    public static string ShowOriginal => P("Показувати текст мовою оригіналу", "Show the original text", "Zobrazovat původní text");
    public static string SaveText(string folder) => P($"Зберігати текст у «Документи \\ {folder}»",
        $"Save the text to Documents \\ {folder}", $"Ukládat text do složky Dokumenty \\ {folder}");
    public static string Done => P("Готово", "Done", "Hotovo");

    // Звук
    public static string NoDevice => P("Не знайдено пристрою відтворення звуку", "No audio playback device found", "Nenalezeno žádné zařízení pro přehrávání zvuku");
    public static string CannotListen(string d) => P($"Не вдалося слухати «{d}»", $"Could not listen to “{d}”", $"Nepodařilo se poslouchat „{d}“");
    public static string AudioAccess => P("Помилка доступу до звуку Windows", "Windows audio access error", "Chyba přístupu ke zvuku Windows");

    // Завантаження
    public static string PartVad => P("Визначення мовлення", "Speech detection", "Detekce řeči");
    public static string PartNode => P("Рушій перекладу", "Translation engine", "Překladový modul");
    public static string PartAsr => P("Модель розпізнавання", "Speech recognition model", "Model rozpoznávání řeči");
    public static string PartPair(string pair) => P("Модель перекладу ", "Translation model ", "Překladový model ") + pair;
    public static string Unpacking => P("Розпаковую модель розпізнавання (1–3 хвилини)…",
        "Unpacking the speech recognition model (1–3 minutes)…", "Rozbaluji model rozpoznávání řeči (1–3 minuty)…");
    public static string Progress(string title, double have, double total) => total > 0
        ? P($"{title}: {have:0} з {total:0} МБ", $"{title}: {have:0} of {total:0} MB", $"{title}: {have:0} z {total:0} MB")
        : P($"{title}: {have:0} МБ", $"{title}: {have:0} MB", $"{title}: {have:0} MB");
    public static string Retry(string title, int n) => P($"{title}: повторна спроба {n} з 5…",
        $"{title}: attempt {n} of 5…", $"{title}: pokus {n} z 5…");
    public static string MissingFile(string f) => P("В архіві моделі немає файлу ", "The model archive is missing the file ", "V archivu modelu chybí soubor ") + f;
    public static string ConnectionLost => P("З'єднання обірвалося", "The connection was lost", "Spojení bylo přerušeno");
    public static string Corrupted(string f) => P("Файл пошкоджено під час завантаження: ", "The file was damaged during download: ", "Soubor se při stahování poškodil: ") + f;
    public static string EngineStopped => P("Рушій перекладу зупинився", "The translation engine stopped", "Překladový modul se zastavil");

    /// <summary>Назва мови поточною мовою програми.</summary>
    public static string Language(string code) => code switch
    {
        "en" => P("Англійська", "English", "Angličtina"),
        "cs" => P("Чеська", "Czech", "Čeština"),
        "sk" => P("Словацька", "Slovak", "Slovenština"),
        "de" => P("Німецька", "German", "Němčina"),
        "pl" => P("Польська", "Polish", "Polština"),
        "fr" => P("Французька", "French", "Francouzština"),
        "es" => P("Іспанська", "Spanish", "Španělština"),
        "it" => P("Італійська", "Italian", "Italština"),
        "pt" => P("Португальська", "Portuguese", "Portugalština"),
        "nl" => P("Нідерландська", "Dutch", "Nizozemština"),
        "ro" => P("Румунська", "Romanian", "Rumunština"),
        "hu" => P("Угорська", "Hungarian", "Maďarština"),
        "bg" => P("Болгарська", "Bulgarian", "Bulharština"),
        "hr" => P("Хорватська", "Croatian", "Chorvatština"),
        "sl" => P("Словенська", "Slovenian", "Slovinština"),
        "da" => P("Данська", "Danish", "Dánština"),
        "sv" => P("Шведська", "Swedish", "Švédština"),
        "fi" => P("Фінська", "Finnish", "Finština"),
        "et" => P("Естонська", "Estonian", "Estonština"),
        "lv" => P("Латиська", "Latvian", "Lotyština"),
        "lt" => P("Литовська", "Lithuanian", "Litevština"),
        "el" => P("Грецька", "Greek", "Řečtina"),
        "ru" => P("Російська", "Russian", "Ruština"),
        "uk" => P("Українська", "Ukrainian", "Ukrajinština"),
        _ => code,
    };
}
