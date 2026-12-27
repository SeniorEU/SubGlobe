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
    readonly NativeMenuItem _settings = new();
    readonly NativeMenuItem _exit = new();
    readonly TrayIcon _icon;

    public Tray(Application app, OverlayWindow overlay)
    {
        _overlay = overlay;
        _power.Click += (_, _) => overlay.SetPower(overlay.Paused);
        _window.Click += (_, _) => ToggleWindow();
        _settings.Click += (_, _) => { overlay.ShowFromTray(); overlay.OpenSettings(); };
        _exit.Click += (_, _) => overlay.Close();

        _icon = new TrayIcon
        {
            Menu = new NativeMenu
            {
                Items = { _power, _window, new NativeMenuItemSeparator(), _settings, new NativeMenuItemSeparator(), _exit },
            },
        };
        _icon.Clicked += (_, _) => ToggleWindow();
        overlay.StateChanged += Update;
        Texts.Changed += Update;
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
        _power.Header = _overlay.Paused ? Texts.TurnOn : Texts.TurnOff;
        _window.Header = _overlay.InTray ? Texts.ShowWindow : Texts.ToTray;
        _settings.Header = Texts.Settings;
        _exit.Header = Texts.Exit;
        _icon.Icon = _overlay.Paused ? _off : _on;
        _icon.ToolTipText = _overlay.Paused ? Texts.TipOff : Texts.TipOn;
    }

    public static WindowIcon LoadIcon(string name)
    {
        using var stream = typeof(Tray).Assembly.GetManifestResourceStream(name)
            ?? throw new FileNotFoundException(name);
        return new WindowIcon(stream);
    }
}
