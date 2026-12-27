using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace SubtytryUA;

public sealed class SettingsWindow : Window
{
    readonly OverlayWindow _overlay;
    readonly List<(string Id, string Name)> _devices = [];
    // Вибране у вікні. Рушій перезапускається лише після закриття, якщо щось із цього змінилося.
    string _language, _target, _device;
    bool _microphone;

    public SettingsWindow(OverlayWindow overlay)
    {
        _overlay = overlay;
        var c = overlay.Config;
        (_language, _target, _device, _microphone) = (c.Language, c.Target, c.Device, c.UseMicrophone);
        Icon = Tray.LoadIcon("app.ico");
        Width = 460;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        Topmost = true;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        try { if (OperatingSystem.IsWindows()) _devices.AddRange(WindowsAudio.Devices()); }
        catch (Exception e) { Log.Write("devices: " + e.Message); }
        if (_devices.All(d => d.Id != _device)) _device = "auto";

        Closed += (_, _) =>
        {
            var changed = _language != c.Language || _target != c.Target || _device != c.Device || _microphone != c.UseMicrophone;
            (c.Language, c.Target, c.Device, c.UseMicrophone) = (_language, _target, _device, _microphone);
            c.Save();
            if (changed) overlay.Restart(download: false);
        };
        Build();
    }

    void Build()
    {
        var c = _overlay.Config;
        Title = $"{Texts.Settings} · {Texts.Title}";

        var ui = Choice(Texts.All, c.Ui, code =>
        {
            // Хто перемикає програму на свою мову, той зазвичай хоче нею і субтитри.
            if (_target == c.Ui) _target = code;
            c.Ui = code;
            Texts.Use(code);
            // Список ще обробляє вибір, тому перебудовуємо вікно після нього.
            Dispatcher.UIThread.Post(Build);
        });
        var spoken = Choice(Languages.All.Select(l => (l, Texts.Language(l))), _language, code => _language = code);
        var target = Choice(Languages.Targets.Select(l => (l, Texts.Language(l))), _target, code => _target = code);
        var device = Choice(_devices.Prepend(("auto", Texts.AutoDevice)), _device, id => _device = id);

        var mic = new CheckBox { Content = Texts.Microphone, IsChecked = _microphone };
        var original = new CheckBox { Content = Texts.ShowOriginal, IsChecked = c.ShowOriginal };
        var transcript = new CheckBox { Content = Texts.SaveText(Path.GetFileName(Paths.Transcripts)), IsChecked = c.SaveTranscript };
        var size = new Slider { Minimum = 14, Maximum = 60, Value = c.FontSize };
        var opacity = new Slider { Minimum = 0.2, Maximum = 1, Value = c.Opacity };

        mic.IsCheckedChanged += (_, _) => _microphone = mic.IsChecked == true;
        size.PropertyChanged += (_, e) => { if (e.Property == Slider.ValueProperty) { c.FontSize = size.Value; _overlay.ApplyLook(); } };
        opacity.PropertyChanged += (_, e) => { if (e.Property == Slider.ValueProperty) { c.Opacity = opacity.Value; _overlay.ApplyLook(); } };
        original.IsCheckedChanged += (_, _) => { c.ShowOriginal = original.IsChecked == true; _overlay.ApplyLook(); };
        transcript.IsCheckedChanged += (_, _) => c.SaveTranscript = transcript.IsChecked == true;

        var done = new Button { Content = Texts.Done, IsDefault = true, HorizontalAlignment = HorizontalAlignment.Right };
        done.Click += (_, _) => Close();

        Content = new StackPanel
        {
            Margin = new Thickness(20), Spacing = 8,
            Children =
            {
                Label(Texts.AppLanguage), ui,
                Label(Texts.Spoken), spoken,
                Label(Texts.TranslateTo), target,
                Label(Texts.AudioSource), device, mic,
                Label(Texts.TextSize), size,
                Label(Texts.Background), opacity,
                original, transcript, done,
            },
        };
    }

    static ComboBox Choice(IEnumerable<(string Id, string Name)> options, string selected, Action<string> pick)
    {
        var all = options.ToList();
        var box = new ComboBox
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            ItemsSource = all.Select(o => o.Name).ToList(),
            SelectedIndex = Math.Max(0, all.FindIndex(o => o.Id == selected)),
        };
        box.SelectionChanged += (_, _) => { if (box.SelectedIndex >= 0) pick(all[box.SelectedIndex].Id); };
        return box;
    }

    static TextBlock Label(string text) => new() { Text = text, Foreground = Brushes.Silver, Margin = new Thickness(0, 6, 0, 0) };
}
