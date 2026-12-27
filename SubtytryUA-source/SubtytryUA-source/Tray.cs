using Avalonia;
using Avalonia.Controls;

namespace SubtytryUA;

/// <summary>Значок біля годинника: вмикає субтитри, ховає і повертає вікно.</summary>
public sealed class Tray
{
    readonly OverlayWindow _overlay;
    readonly WindowIcon _on = LoadIcon("app.ico");
    readonly WindowIcon _off = LoadIcon("app-off.ico");
    readonly NativeMenuItem _power = new();
    readonly NativeMenuItem _window = new();
    readonly TrayIcon _icon;

    public Tray(Application app, OverlayWindow overlay)
    {
        _overlay = overlay;
        var settings = new NativeMenuItem("Налаштування");
        var exit = new NativeMenuItem("Вийти");
        _power.Click += (_, _) => overlay.SetPower(overlay.Paused);
        _window.Click += (_, _) => ToggleWindow();
        settings.Click += (_, _) => { overlay.ShowFromTray(); overlay.OpenSettings(); };
        exit.Click += (_, _) => overlay.Close();

        _icon = new TrayIcon
        {
            Menu = new NativeMenu
            {
                Items = { _power, _window, new NativeMenuItemSeparator(), settings, new NativeMenuItemSeparator(), exit },
            },
        };
        _icon.Clicked += (_, _) => ToggleWindow();
        overlay.StateChanged += Update;
        Update();
        TrayIcon.SetIcons(app, [_icon]);
    }

    void ToggleWindow()
    {
        if (_overlay.InTray) _overlay.ShowFromTray();
        else _overlay.HideToTray();
    }

    void Update()
    {
        _power.Header = _overlay.Paused ? "Увімкнути субтитри" : "Вимкнути субтитри";
        _window.Header = _overlay.InTray ? "Показати вікно" : "Згорнути в трей";
        _icon.Icon = _overlay.Paused ? _off : _on;
        _icon.ToolTipText = _overlay.Paused ? "Субтитри UA: вимкнено" : "Субтитри UA: увімкнено";
    }

    public static WindowIcon LoadIcon(string name)
    {
        using var stream = typeof(Tray).Assembly.GetManifestResourceStream(name)
            ?? throw new FileNotFoundException(name);
        return new WindowIcon(stream);
    }
}
