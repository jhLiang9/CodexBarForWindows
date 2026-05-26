using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using CodexBar.Core.Models;
using CodexBar.Core.Providers;
using CodexBar.Core.Storage;

namespace CodexBar.App.UI;

public partial class UsagePopup : Window
{
    private readonly UsageStore _store;
    private readonly ProviderRegistry _registry;
    private readonly RefreshScheduler _scheduler;

    public UsagePopup(UsageStore store, ProviderRegistry registry, RefreshScheduler scheduler)
    {
        _store = store;
        _registry = registry;
        _scheduler = scheduler;
        InitializeComponent();

        _store.ProviderUpdated += OnProviderUpdated;
        RefreshCards();
    }

    private void OnProviderUpdated(string providerId, UsageResult result)
    {
        Dispatcher.Invoke(RefreshCards);
    }

    private void RefreshCards()
    {
        ProviderCardsPanel.Children.Clear();
        var allResults = _store.GetAll();
        var errorCount = 0;

        foreach (var provider in _registry.All)
        {
            var result = allResults.GetValueOrDefault(provider.ProviderId);
            var card = CreateProviderCard(provider, result);
            ProviderCardsPanel.Children.Add(card);
            if (result?.Status == ProviderStatus.Error)
                errorCount++;
        }

        LastRefreshLabel.Text = allResults.Count > 0
            ? $"Updated {allResults.Values.Max(r => r.FetchedAt):HH:mm}"
            : "No data";

        ErrorCountLabel.Text = errorCount > 0 ? $"{errorCount} error(s)" : "";
    }

    private static Border CreateProviderCard(IProvider provider, UsageResult? result)
    {
        var border = new Border
        {
            Background = new SolidColorBrush(
                result?.Status == ProviderStatus.Error
                    ? Color.FromRgb(50, 30, 30)
                    : Color.FromRgb(40, 40, 40)),
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(8),
            Margin = new Thickness(0, 0, 0, 4)
        };

        var panel = new StackPanel();

        var header = new DockPanel();
        var nameText = new TextBlock
        {
            Text = provider.DisplayName,
            Foreground = Brushes.White,
            FontWeight = FontWeights.SemiBold,
            FontSize = 12
        };
        header.Children.Add(nameText);

        if (result?.Status == ProviderStatus.Error)
        {
            var errorText = new TextBlock
            {
                Text = result.ErrorMessage ?? "Error",
                Foreground = new SolidColorBrush(Color.FromRgb(255, 100, 100)),
                FontSize = 10,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            header.Children.Add(errorText);
        }
        else if (result?.TierName != null)
        {
            var tierText = new TextBlock
            {
                Text = result.TierName,
                Foreground = new SolidColorBrush(Color.FromRgb(150, 150, 150)),
                FontSize = 10,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            header.Children.Add(tierText);
        }

        panel.Children.Add(header);

        if (result?.Meters != null)
        {
            foreach (var meter in result.Meters)
            {
                var meterPanel = CreateMeterBar(meter);
                panel.Children.Add(meterPanel);
            }
        }

        border.Child = panel;
        return border;
    }

    private static DockPanel CreateMeterBar(MeterValue meter)
    {
        var panel = new DockPanel { Margin = new Thickness(0, 4, 0, 0) };

        var label = new TextBlock
        {
            Text = meter.Label ?? meter.Type.ToString(),
            Foreground = new SolidColorBrush(Color.FromRgb(180, 180, 180)),
            FontSize = 10,
            Width = 60
        };
        panel.Children.Add(label);

        var barBg = new Border
        {
            Height = 8,
            CornerRadius = new CornerRadius(4),
            Background = new SolidColorBrush(Color.FromRgb(60, 60, 60)),
            Margin = new Thickness(4, 0, 4, 0)
        };

        var fill = new Border
        {
            Height = 8,
            CornerRadius = new CornerRadius(4),
            Background = new SolidColorBrush(GetMeterColor(meter.Percentage)),
            HorizontalAlignment = HorizontalAlignment.Left
        };

        // Set width proportionally when loaded
        barBg.Loaded += (_, _) =>
        {
            fill.Width = Math.Max(2, barBg.ActualWidth * Math.Clamp(meter.Percentage / 100, 0, 1));
        };

        var grid = new Grid();
        grid.Children.Add(barBg);
        grid.Children.Add(fill);

        panel.Children.Add(grid);

        if (meter.ResetsAt.HasValue)
        {
            var resetText = new TextBlock
            {
                Text = meter.ResetLabel,
                Foreground = new SolidColorBrush(Color.FromRgb(120, 120, 120)),
                FontSize = 9,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            };
            panel.Children.Add(resetText);
        }

        return panel;
    }

    private static Color GetMeterColor(double percentage)
    {
        if (percentage > 80) return Color.FromRgb(240, 80, 80);
        if (percentage > 50) return Color.FromRgb(240, 200, 80);
        return Color.FromRgb(80, 200, 120);
    }

    private async void OnRefreshClick(object sender, RoutedEventArgs e)
    {
        await _scheduler.RefreshOnceAsync();
        Dispatcher.Invoke(RefreshCards);
    }

    private void OnDeactivated(object? sender, EventArgs e) => Hide();

    protected override void OnClosed(EventArgs e)
    {
        _store.ProviderUpdated -= OnProviderUpdated;
        base.OnClosed(e);
    }
}
