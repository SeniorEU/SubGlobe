using System.Text.Json;

namespace SubtytryUA;

public sealed class Settings
{
    public string Language { get; set; } = "en";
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
        try { return JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new(); }
        catch (Exception) { return new(); }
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
    public static string Node => Path.Combine(Root, OperatingSystem.IsWindows() ? "node.exe" : "node");
    public static string Pair(string pair) => Path.Combine(Models, "mt", pair);
    public static string Transcripts => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Субтитри UA");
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
    public static readonly (string Code, string Name)[] All =
    [
        ("en", "Англійська"), ("cs", "Чеська"), ("sk", "Словацька"), ("de", "Німецька"), ("pl", "Польська"),
        ("fr", "Французька"), ("es", "Іспанська"), ("it", "Італійська"), ("pt", "Португальська"),
        ("nl", "Нідерландська"), ("ro", "Румунська"), ("hu", "Угорська"), ("bg", "Болгарська"),
        ("hr", "Хорватська"), ("sl", "Словенська"), ("da", "Данська"), ("sv", "Шведська"), ("fi", "Фінська"),
        ("et", "Естонська"), ("lv", "Латиська"), ("lt", "Литовська"), ("el", "Грецька"), ("ru", "Російська"),
        ("uk", "Українська (без перекладу)"),
    ];

    /// <summary>Ланцюжок моделей: з англійської напряму, з решти мов через англійську.</summary>
    public static string[] Chain(string code) => code switch
    {
        "uk" => [],
        "en" => ["en-uk"],
        _ => [code + "-en", "en-uk"],
    };
}
