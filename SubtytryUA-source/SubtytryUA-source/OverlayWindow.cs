using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace SubtytryUA;

/// <summary>Напівпрозоре вікно субтитрів поверх інших вікон.</summary>
public sealed class OverlayWindow : Window
{
    const int HistoryLimit = 200;

    public Settings Config { get; } = Settings.Load();

    readonly Border _back = new() { CornerRadius = new CornerRadius(12), Padding = new Thickness(18, 6, 18, 12) };
    readonly StackPanel _lines = new() { Spacing = 8 };
    readonly ScrollViewer _scroll = new()
    {
        VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
        HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
    };
    readonly TextBlock _status = new()
        { FontSize = 13, Foreground = Brushes.Silver, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
    readonly Button _pause;
    readonly Button _gear;
    readonly Button _hide;
    readonly Button _close;
    Action? _prompt;
    readonly Button _action = new() { IsVisible = false, HorizontalAlignment = HorizontalAlignment.Center, FontSize = 16, Padding = new Thickness(20, 8) };
    readonly Dictionary<int, Control> _drafts = [];
    readonly SemaphoreSlim _switching = new(1, 1);
    readonly DispatcherTimer _tick = new() { Interval = TimeSpan.FromSeconds(2) };

    Engine? _engine;
    IAudioInput? _audio;
    CancellationTokenSource _cancel = new();
    SettingsWindow? _settings;
    string? _audioProblem;
    bool _paused;
    bool _running;
    bool _started;

    public bool Paused => _paused;
    public bool InTray { get; private set; }
    /// <summary>Змінилося те, що показує значок у треї: увімкнено/вимкнено, вікно видно/сховано.</summary>
    public event Action? StateChanged;

    public OverlayWindow()
    {
        Texts.Use(Config.Ui);
        Icon = Tray.LoadIcon("app.ico");
        SystemDecorations = SystemDecorations.None;
        Topmost = true;
        Background = Brushes.Transparent;
        TransparencyLevelHint = [WindowTransparencyLevel.Transparent];
        MinWidth = 360;
        MinHeight = 110;
        Width = Config.Width;
        Height = Config.Height;

        _pause = IconButton("⏸", TogglePause);
        _gear = IconButton("⚙", OpenSettings);
        _hide = IconButton("—", HideToTray);
        _close = IconButton("✕", Close);
        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 4,
            Children =
            {
                _pause, _gear, _hide, _close,
            },
        };
        var bar = new DockPanel { Height = 30, LastChildFill = true };
        DockPanel.SetDock(buttons, Dock.Right);
        bar.Children.Add(buttons);
        bar.Children.Add(_status);

        _scroll.Content = _lines;
        var root = new DockPanel();
        DockPanel.SetDock(bar, Dock.Top);
        root.Children.Add(bar);
        root.Children.Add(new Panel { Children = { _scroll, _action } });
        _back.Child = root;

        // Кут для зміни розміру.
        var grip = new TextBlock
        {
            Text = "◢", FontSize = 14, Foreground = Brushes.Gray, Cursor = new Cursor(StandardCursorType.BottomRightCorner),
            HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 5, 2),
        };
        grip.PointerPressed += (_, e) => { e.Handled = true; BeginResizeDrag(WindowEdge.SouthEast, e); };
        Content = new Panel { Children = { _back, grip } };

        _back.PointerPressed += (_, e) =>
        {
            if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) BeginMoveDrag(e);
        };
        _action.Click += (_, _) => { _action.IsVisible = false; Restart(download: true); };
        _tick.Tick += (_, _) => Tick();
        ApplyLook();
        ApplyTexts();
        Texts.Changed += ApplyTexts;
        Opened += (_, _) =>
        {
            Place();
            Dispatcher.UIThread.Post(Place, DispatcherPriority.Background);
            // Після повернення з трею вікно «відкривається» знову, а рушій уже працює.
            if (_started) return;
            _started = true;
            _tick.Start();
            Restart(download: false);
        };
        Closing += OnClosing;
    }

    static Button IconButton(string icon, Action click)
    {
        var b = new Button
        {
            Content = icon, FontSize = 14, Width = 32, Height = 28, Padding = new Thickness(0), Background = Brushes.Transparent,
            HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center,
        };
        b.Click += (_, _) => click();
        return b;
    }

    void ApplyTexts()
    {
        Title = Texts.Title;
        ToolTip.SetTip(_pause, _paused ? Texts.Resume : Texts.Pause);
        ToolTip.SetTip(_gear, Texts.Settings);
        ToolTip.SetTip(_hide, Texts.ToTray);
        ToolTip.SetTip(_close, Texts.CloseApp);
        if (_action.IsVisible) _prompt?.Invoke();
        Tick();
    }

    /// <summary>Показує повідомлення з кнопкою. Після зміни мови програми воно перекладається.</summary>
    void Prompt(Func<string> status, Func<string> action)
    {
        _prompt = () => (_status.Text, _action.Content) = (status(), action());
        _prompt();
        _action.IsVisible = true;
    }

    void Place()
    {
        var saved = Config is { X: { } x, Y: { } y } ? new PixelPoint(x, y) : (PixelPoint?)null;
        // Збережене місце може бути на моніторі, якого вже немає.
        if (saved is { } p && Screens.All.Any(s => s.WorkingArea.Contains(new PixelPoint(p.X + 60, p.Y + 20))))
        {
            Position = p;
            return;
        }
        if ((Screens.Primary ?? Screens.All.FirstOrDefault()) is not { } screen) return;
        var area = screen.WorkingArea;
        Width = Math.Min(Width, area.Width / screen.Scaling - 40);
        Position = new PixelPoint(
            area.X + (int)((area.Width - Width * screen.Scaling) / 2),
            area.Y + (int)(area.Height - (Height + 30) * screen.Scaling));
    }

    public void ApplyLook()
    {
        _back.Background = new SolidColorBrush(Color.FromArgb((byte)(255 * Config.Opacity), 12, 14, 20));
        foreach (var line in _lines.Children.OfType<StackPanel>()) Style(line);
        _scroll.ScrollToEnd();
    }

    void Style(StackPanel line)
    {
        var original = (TextBlock)line.Children[0];
        var translation = (TextBlock)line.Children[1];
        original.IsVisible = Config.ShowOriginal && original.Text != translation.Text;
        original.FontSize = Math.Max(12, Config.FontSize * 0.58);
        translation.FontSize = Config.FontSize;
    }

    /// <summary>Перезапускає обробку з поточними налаштуваннями.</summary>
    public async void Restart(bool download)
    {
        _cancel.Cancel();
        await _switching.WaitAsync();
        var cancel = _cancel = new CancellationTokenSource();
        try
        {
            _running = false;
            await StopAsync();
            var (language, target) = (Config.Language, Config.Target);
            if (!Downloader.Ready(language, target))
            {
                if (!download)
                {
                    Prompt(() => Downloader.AsrReady ? Texts.NeedPair : Texts.NeedAllModels, () => Texts.Download);
                    return;
                }
                await Task.Run(() => Downloader.EnsureAsync(language, target, SetStatus, cancel.Token));
            }
            _action.IsVisible = false;
            SetStatus(Texts.LoadingModels);
            _engine = await Task.Run(() => new Engine(language, target, s => Dispatcher.UIThread.Post(() => Show(s)), Failed));
            if (!_paused) StartAudio();
            _running = true;
            Tick();
        }
        catch (OperationCanceledException) { }
        catch (Exception e) { Failed(e); }
        finally { _switching.Release(); }
    }

    void StartAudio()
    {
        if (_engine is not { } engine) return;
        _audioProblem = null;
        if (Program.TestFile is { } file) _audio = new FileAudio(file, engine.Feed);
        else if (OperatingSystem.IsWindows())
            _audio = new WindowsAudio(Config.Device, Config.UseMicrophone, engine.Feed, p => _audioProblem = p);
    }

    async Task StopAsync()
    {
        var (audio, engine) = (_audio, _engine);
        (_audio, _engine) = (null, null);
        await Task.Run(() => { audio?.Dispose(); engine?.Dispose(); });
        foreach (var draft in _drafts.Values) _lines.Children.Remove(draft);
        _drafts.Clear();
    }

    void Failed(Exception e)
    {
        Log.Write("error: " + e);
        Dispatcher.UIThread.Post(() =>
        {
            _running = false;
            Prompt(() => Texts.Error(e.Message), () => Texts.TryAgain);
        });
    }

    void SetStatus(string text) => Dispatcher.UIThread.Post(() => _status.Text = text);

    void Tick()
    {
        KeepOnTop();
        if (!_running || _engine is null) return;
        var name = Config.Language == Config.Target ? Texts.Language(Config.Language)
            : $"{Texts.Language(Config.Language)} → {Texts.Language(Config.Target)}";
        _status.Text = _paused ? Texts.Paused
            : _audioProblem ?? (_engine.Backlog > 4
                ? $"{name} · {Texts.Behind(_engine.Backlog)}"
                : $"{name} · {Texts.Listening}");
    }

    void TogglePause()
    {
        _paused = !_paused;
        _pause.Content = _paused ? "▶" : "⏸";
        ToolTip.SetTip(_pause, _paused ? Texts.Resume : Texts.Pause);
        if (_running)
        {
            var audio = _audio;
            _audio = null;
            Task.Run(() => audio?.Dispose());
            if (!_paused) StartAudio();
        }
        Tick();
        StateChanged?.Invoke();
    }

    /// <summary>Вмикає субтитри разом із вікном, бо текст видно лише в ньому, або вимикає прослуховування.</summary>
    public void SetPower(bool on)
    {
        if (on == _paused) TogglePause();
        if (on) ShowFromTray();
    }

    /// <summary>Ховає вікно. Субтитри далі працюють, тож після повернення видно пропущені фрази.</summary>
    public void HideToTray()
    {
        if (InTray) return;
        _settings?.Close();
        SavePlace();
        InTray = true;
        Hide();
        StateChanged?.Invoke();
    }

    public void ShowFromTray()
    {
        if (InTray)
        {
            InTray = false;
            Show();
            StateChanged?.Invoke();
        }
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Activate();
        KeepOnTop();
    }

    void SavePlace()
    {
        // У згорнутого вікна Windows повертає несправжні координати.
        if (WindowState != WindowState.Normal) return;
        (Config.X, Config.Y, Config.Width, Config.Height) = (Position.X, Position.Y, Width, Height);
        Config.Save();
    }

    void Show(Subtitle s)
    {
        if (_engine is null) return;
        var follow = _scroll.Offset.Y >= _scroll.Extent.Height - _scroll.Viewport.Height - 40;
        if (_drafts.Remove(s.Channel, out var old)) _lines.Children.Remove(old);
        if (s.Translation.Length > 0)
        {
            var line = new StackPanel
            {
                Children =
                {
                    new TextBlock { Text = s.Original, TextWrapping = TextWrapping.Wrap, Foreground = Brushes.DarkGray },
                    new TextBlock
                    {
                        Text = s.Translation, TextWrapping = TextWrapping.Wrap,
                        Foreground = s.Final ? Brushes.White : new SolidColorBrush(Color.FromRgb(255, 224, 130)),
                    },
                },
            };
            Style(line);
            _lines.Children.Add(line);
            if (s.Final) SaveLine(s);
            else _drafts[s.Channel] = line;
            while (_lines.Children.Count > HistoryLimit) _lines.Children.RemoveAt(0);
        }
        if (follow) Dispatcher.UIThread.Post(_scroll.ScrollToEnd, DispatcherPriority.Background);
    }

    void SaveLine(Subtitle s)
    {
        if (!Config.SaveTranscript) return;
        try
        {
            Directory.CreateDirectory(Paths.Transcripts);
            File.AppendAllText(Path.Combine(Paths.Transcripts, $"{DateTime.Now:yyyy-MM-dd}.txt"),
                $"[{DateTime.Now:HH:mm:ss}] {s.Translation}{Environment.NewLine}           {s.Original}{Environment.NewLine}");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Log.Write("transcript: " + e.Message); }
    }

    public void OpenSettings()
    {
        if (_settings is not null) { _settings.Activate(); return; }
        _settings = new SettingsWindow(this);
        _settings.Closed += (_, _) => _settings = null;
        _settings.Show(this);
    }

    void KeepOnTop()
    {
        // Повноекранний плеєр може перекрити вікно, тому піднімаємо його без захоплення фокуса.
        if (OperatingSystem.IsWindows() && IsVisible && _settings is null && TryGetPlatformHandle() is { } h)
            SetWindowPos(h.Handle, -1, 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010);
    }

    [DllImport("user32.dll")]
    static extern bool SetWindowPos(nint window, nint after, int x, int y, int w, int h, uint flags);

    void OnClosing(object? sender, WindowClosingEventArgs e)
    {
        _tick.Stop();
        _cancel.Cancel();
        if (!InTray) SavePlace();
        _audio?.Dispose();
        _engine?.Dispose();
    }
}
