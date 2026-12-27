using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace SubtytryUA;

public sealed class SettingsWindow : Window
{
    public SettingsWindow(OverlayWindow overlay)
    {
        var c = overlay.Config;
        Title = "Налаштування · Субтитри UA";
        Width = 460;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        Topmost = true;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        var language = new ComboBox { HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch };
        language.ItemsSource = Languages.All.Select(l => l.Name).ToList();
        language.SelectedIndex = Array.FindIndex(Languages.All, l => l.Code == c.Language);

        var devices = new List<(string Id, string Name)> { ("auto", "Автоматично (рекомендовано)") };
        try { if (OperatingSystem.IsWindows()) devices.AddRange(WindowsAudio.Devices()); }
        catch (Exception e) { Log.Write("devices: " + e.Message); }
        var device = new ComboBox { HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch };
        device.ItemsSource = devices.Select(d => d.Name).ToList();
        device.SelectedIndex = Math.Max(0, devices.FindIndex(d => d.Id == c.Device));

        var mic = new CheckBox { Content = "Слухати також мікрофон", IsChecked = c.UseMicrophone };
        var original = new CheckBox { Content = "Показувати текст мовою оригіналу", IsChecked = c.ShowOriginal };
        var transcript = new CheckBox { Content = "Зберігати текст у «Документи \\ Субтитри UA»", IsChecked = c.SaveTranscript };
        var size = new Slider { Minimum = 14, Maximum = 60, Value = c.FontSize };
        var opacity = new Slider { Minimum = 0.2, Maximum = 1, Value = c.Opacity };

        size.PropertyChanged += (_, e) => { if (e.Property == Slider.ValueProperty) { c.FontSize = size.Value; overlay.ApplyLook(); } };
        opacity.PropertyChanged += (_, e) => { if (e.Property == Slider.ValueProperty) { c.Opacity = opacity.Value; overlay.ApplyLook(); } };
        original.IsCheckedChanged += (_, _) => { c.ShowOriginal = original.IsChecked == true; overlay.ApplyLook(); };
        transcript.IsCheckedChanged += (_, _) => c.SaveTranscript = transcript.IsChecked == true;

        var done = new Button { Content = "Готово", IsDefault = true, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right };
        done.Click += (_, _) => Close();
        Closed += (_, _) =>
        {
            var code = Languages.All[Math.Max(0, language.SelectedIndex)].Code;
            var id = devices[Math.Max(0, device.SelectedIndex)].Id;
            var changed = code != c.Language || id != c.Device || (mic.IsChecked == true) != c.UseMicrophone;
            (c.Language, c.Device, c.UseMicrophone) = (code, id, mic.IsChecked == true);
            c.Save();
            if (changed) overlay.Restart(download: false);
        };

        Content = new StackPanel
        {
            Margin = new Thickness(20), Spacing = 8,
            Children =
            {
                Label("Якою мовою говорять"), language,
                Label("Звідки брати звук"), device, mic,
                Label("Розмір тексту"), size,
                Label("Непрозорість фону"), opacity,
                original, transcript, done,
            },
        };
    }

    static TextBlock Label(string text) => new() { Text = text, Foreground = Brushes.Silver, Margin = new Thickness(0, 6, 0, 0) };
}
