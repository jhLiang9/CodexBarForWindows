using System.Windows;
using System.Windows.Controls;
using CodexBar.App.UI;
using CodexBar.Core.Models;
using CodexBar.Core.Providers;
using CodexBar.Core.Storage;
using Hardcodet.Wpf.TaskbarNotification;

namespace CodexBar.App.Tray;

public sealed class TrayIconController : IDisposable
{
    private readonly UsageStore _store;
    private readonly RefreshScheduler _scheduler;
    private readonly ProviderRegistry _registry;
    private readonly CredentialStore _credentialStore;
    private TaskbarIcon? _notifyIcon;
    private UsagePopup? _popup;
    private SettingsWindow? _settingsWindow;

    public TrayIconController(UsageStore store, RefreshScheduler scheduler, ProviderRegistry registry, CredentialStore credentialStore)
    {
        _store = store;
        _scheduler = scheduler;
        _registry = registry;
        _credentialStore = credentialStore;
    }

    public void Initialize()
    {
        _notifyIcon = new TaskbarIcon
        {
            ToolTipText = "CodexBar",
            ContextMenu = CreateContextMenu(),
        };

        _notifyIcon.TrayLeftMouseDown += OnTrayLeftClick;

        // Set initial icon (no data)
        UpdateIconWithUsage(0, 0, false);

        // Subscribe to store changes for icon updates
        _store.StoreRefreshed += () => Application.Current.Dispatcher.Invoke(UpdateIconFromStore);
    }

    private ContextMenu CreateContextMenu()
    {
        var menu = new ContextMenu();

        var openItem = new MenuItem { Header = "Open Panel" };
        openItem.Click += (_, _) => ShowPopup();
        menu.Items.Add(openItem);

        var settingsItem = new MenuItem { Header = "Settings" };
        settingsItem.Click += (_, _) => ShowSettings();
        menu.Items.Add(settingsItem);

        var refreshItem = new MenuItem { Header = "Refresh Now" };
        refreshItem.Click += async (_, _) =>
        {
            await _scheduler.RefreshOnceAsync();
            Application.Current.Dispatcher.Invoke(UpdateIconFromStore);
        };
        menu.Items.Add(refreshItem);

        menu.Items.Add(new Separator());

        var exitItem = new MenuItem { Header = "Exit" };
        exitItem.Click += (_, _) => Application.Current.Shutdown();
        menu.Items.Add(exitItem);

        return menu;
    }

    private void OnTrayLeftClick(object? sender, RoutedEventArgs e) => ShowPopup();

    private void ShowPopup()
    {
        if (_popup == null || !_popup.IsLoaded)
        {
            _popup = new UsagePopup(_store, _registry, _scheduler);
        }
        _popup.Show();
        _popup.Activate();
    }

    private void ShowSettings()
    {
        if (_settingsWindow == null || !_settingsWindow.IsLoaded)
        {
            _settingsWindow = new SettingsWindow(_registry, _scheduler, _credentialStore);
        }
        _settingsWindow.Show();
        _settingsWindow.Activate();
    }

    private void UpdateIconFromStore()
    {
        var allResults = _store.GetAll();
        if (allResults.Count == 0)
        {
            UpdateIconWithUsage(0, 0, false);
            return;
        }

        double maxSessionPct = 0, maxWeeklyPct = 0;
        foreach (var result in allResults.Values)
        {
            foreach (var meter in result.Meters)
            {
                var pct = meter.Percentage / 100.0;
                if (meter.Type == MeterType.Session && pct > maxSessionPct)
                    maxSessionPct = pct;
                if (meter.Type == MeterType.Weekly && pct > maxWeeklyPct)
                    maxWeeklyPct = pct;
            }
        }

        UpdateIconWithUsage(maxSessionPct, maxWeeklyPct, true);
    }

    private void UpdateIconWithUsage(double sessionPct, double weeklyPct, bool hasData)
    {
        if (_notifyIcon == null) return;
        _notifyIcon.Icon = IconRenderer.RenderWithUsage(sessionPct, weeklyPct, false, hasData);
        _notifyIcon.ToolTipText = hasData
            ? $"CodexBar — Session: {sessionPct:P0}  Weekly: {weeklyPct:P0}"
            : "CodexBar — no data yet";
    }

    public void Dispose()
    {
        _notifyIcon?.Dispose();
    }
}

public enum IconState
{
    Normal,
    Dimmed,
    Error
}
