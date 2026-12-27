using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;

namespace SubtytryUA;

public static class Program
{
    /// <summary>--file шлях.wav: замість звуку комп'ютера взяти файл; --console: без вікна.</summary>
    public static string? TestFile;

    /// <summary>Повторний запуск (наприклад, з ярлика) просить уже запущену програму показати вікно.</summary>
    public static EventWaitHandle? ShowRequest;

    [STAThread]
    public static int Main(string[] args)
    {
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Log.Write("fatal: " + e.ExceptionObject);
        TaskScheduler.UnobservedTaskException += (_, e) => Log.Write("task: " + e.Exception);
        var at = Array.IndexOf(args, "--file");
        if (at >= 0 && at + 1 < args.Length) TestFile = args[at + 1];
        if (args.Contains("--console")) return RunConsole(args);

        using var show = new EventWaitHandle(false, EventResetMode.AutoReset, "SubtytryUA.show");
        using var single = new Mutex(true, "SubtytryUA.single", out var first);
        if (!first && TestFile is null) { show.Set(); return 0; }
        ShowRequest = show;
        Log.Write($"start {typeof(Program).Assembly.GetName().Version} {Environment.OSVersion} cpu={Environment.ProcessorCount}");
        return BuildAvaloniaApp().StartWithClassicDesktopLifetime([]);
    }

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>().UsePlatformDetect().WithInterFont();

    static int RunConsole(string[] args)
    {
        var at = Array.IndexOf(args, "--lang");
        var language = at >= 0 ? args[at + 1] : "en";
        var to = Array.IndexOf(args, "--to");
        var target = to >= 0 ? args[to + 1] : "uk";
        Downloader.EnsureAsync(language, target, s => Console.Error.WriteLine(s), default).GetAwaiter().GetResult();
        if (TestFile is null) return 0;
        var clock = new System.Diagnostics.Stopwatch();
        Engine? engine = null;
        engine = new Engine(language, target,
            s => Console.WriteLine($"{clock.Elapsed.TotalSeconds,6:0.0}с черга {engine!.Backlog:0.0}с {(s.Final ? "ФРАЗА  " : "чернетка")} {s.Original}\n{"",22}{s.Translation}"),
            e => Console.Error.WriteLine(e));
        clock.Start();
        var file = new FileAudio(TestFile, engine.Feed);
        file.Done.GetAwaiter().GetResult();
        engine.Finish();
        engine.Dispose();
        return 0;
    }
}

public sealed class App : Application
{
    Tray? _tray;

    public override void Initialize()
    {
        RequestedThemeVariant = ThemeVariant.Dark;
        Styles.Add(new FluentTheme());
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var overlay = new OverlayWindow();
            desktop.MainWindow = overlay;
            desktop.ShutdownMode = ShutdownMode.OnMainWindowClose;
            _tray = new Tray(this, overlay);
            if (Program.ShowRequest is { } show)
                ThreadPool.RegisterWaitForSingleObject(show,
                    (_, _) => Dispatcher.UIThread.Post(overlay.ShowFromTray), null, Timeout.Infinite, false);
        }
        base.OnFrameworkInitializationCompleted();
    }
}
