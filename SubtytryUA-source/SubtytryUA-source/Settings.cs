using System.Text.Json;

namespace SubtytryUA;

public sealed class Settings
{
    /// <summary>Мова програми.</summary>
    public string Ui { get; set; } = "uk";
    /// <summary>Мова, якою говорять.</summary>
    public string Language { get; set; } = "en";
    /// <summary>Мова субтитрів.</summary>
    public string Target { get; set; } = "uk";
    /// <summary>"auto" або ідентифікатор пристрою відтворення.</summary>
    public string Device { get; set; } = "auto";
    public bool UseMicrophone { get; set; }
    public bool ShowOriginal { get; set; } = true;
    public bool SaveTranscript { get; set; }
    public double FontSize { get; set; } = 26;
    public double Opacity { get; set; } = 0.75;
    public int? X { get; set; }
    public int? Y { get; set; }
    public double Width { get; set; } = 1000;
    public double Height { get; set; } = 210;

    static string FilePath => Path.Combine(Paths.Root, "settings.json");

    public static Settings Load()
    {
        try { if (JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) is { } saved) return saved; }
        catch (Exception) { }
        // Перший запуск: мова Windows.
        var system = Texts.System();
        return new() { Ui = system, Target = system };
    }

    public void Save()
    {
        try { File.WriteAllText(FilePath, JsonSerializer.Serialize(this)); }
        catch (Exception e) { Log.Write("settings: " + e.Message); }
    }
}

public static class Paths
{
    public static readonly string Root = Directory.CreateDirectory(
        Environment.GetEnvironmentVariable("SUBTYTRY_HOME") ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SubtytryUA")).FullName;
    public static string Models => Path.Combine(Root, "models");
    public static string Asr => Path.Combine(Models, "parakeet-v3");
    public static string Vad => Path.Combine(Models, "silero_vad.onnx");
    /// <summary>У пакеті з Microsoft Store рушій лежить поруч із програмою, інакше завантажується до Root.</summary>
    public static readonly string Node = File.Exists(Path.Combine(AppContext.BaseDirectory, "engine", "node.exe"))
        ? Path.Combine(AppContext.BaseDirectory, "engine", "node.exe")
        : Path.Combine(Root, OperatingSystem.IsWindows() ? "node.exe" : "node");
    public static string Pair(string pair) => Path.Combine(Models, "mt", pair);
    public static string Transcripts
    {
        get
        {
            var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            // У кого текст уже збирається в папці з колишньою назвою програми, у того він лишається в одному місці.
            return new[] { "Субтитри UA", "Subtytry UA" }.Select(name => Path.Combine(documents, name))
                .FirstOrDefault(Directory.Exists) ?? Path.Combine(documents, Texts.Title);
        }
    }
}

public static class Log
{
    static readonly object Gate = new();
    public static string FilePath => Path.Combine(Paths.Root, "log.txt");

    public static void Write(string message)
    {
        lock (Gate)
        {
            try
            {
                if (File.Exists(FilePath) && new FileInfo(FilePath).Length > 1_000_000) File.Delete(FilePath);
                File.AppendAllText(FilePath, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {message}\n");
            }
            catch (IOException) { }
        }
    }
}

public static class Languages
{
    /// <summary>Мови, які розпізнає Parakeet v3 і для яких є моделі перекладу.</summary>
    public static readonly string[] All =
    [
        "en", "cs", "uk", "sk", "de", "pl", "fr", "es", "it", "pt", "nl", "ro", "hu", "bg",
        "hr", "sl", "da", "sv", "fi", "et", "lv", "lt", "el", "ru",
    ];

    /// <summary>Мови, якими можна показувати субтитри.</summary>
    public static readonly string[] Targets = ["en", "cs", "uk"];

    /// <summary>Ланцюжок моделей: якщо жодна з мов не англійська, переклад іде через неї.</summary>
    public static string[] Chain(string from, string to) =>
        from == to ? []
        : from == "en" ? ["en-" + to]
        : to == "en" ? [from + "-en"]
        : [from + "-en", "en-" + to];
}
