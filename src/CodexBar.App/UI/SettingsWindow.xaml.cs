using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Navigation;
using CodexBar.App.Tray;
using CodexBar.Cookies;
using CodexBar.Core.Models;
using CodexBar.Core.Providers;
using CodexBar.Core.Storage;
using CodexBar.Providers.Copilot;
using CodexBar.Providers.Cursor;

namespace CodexBar.App.UI;

public sealed partial class SettingsWindow : Window
{
    private readonly ProviderRegistry _registry;
    private readonly RefreshScheduler _scheduler;
    private readonly CredentialStore _credentialStore;

    public SettingsWindow(ProviderRegistry registry, RefreshScheduler scheduler, CredentialStore credentialStore)
    {
        _registry = registry;
        _scheduler = scheduler;
        _credentialStore = credentialStore;
        InitializeComponent();

        LoadProviders();
        AutoStartCheck.IsChecked = AutoStartHelper.IsEnabled;
    }

    private void LoadProviders()
    {
        ProvidersPanel.Children.Clear();

        foreach (var provider in _registry.All)
        {
            var card = BuildProviderCard(provider);
            ProvidersPanel.Children.Add(card);
        }
    }

    private Border BuildProviderCard(IProvider provider)
    {
        var stack = new StackPanel();

        // Header row: checkbox + credential status
        var header = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };

        var toggle = new CheckBox
        {
            Content = provider.DisplayName,
            Foreground = new SolidColorBrush(Colors.White),
            IsChecked = _credentialStore.IsProviderEnabled(provider.ProviderId),
            Tag = provider.ProviderId,
            FontWeight = FontWeights.Medium
        };
        toggle.Checked += OnProviderToggled;
        toggle.Unchecked += OnProviderToggled;
        DockPanel.SetDock(toggle, Dock.Left);
        header.Children.Add(toggle);

        var credStatus = new TextBlock
        {
            Tag = $"status_{provider.ProviderId}",
            FontSize = 10,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
        };
        header.Children.Add(credStatus);
        UpdateCredentialStatus(credStatus, provider);
        stack.Children.Add(header);

        // Credential type label
        var credLabel = new TextBlock
        {
            Text = "Credentials: " + string.Join(", ", provider.AcceptedCredentials.Select(c => c.ToString())),
            FontSize = 10,
            Margin = new Thickness(0, 0, 0, 4)
        };
        credLabel.SetResourceReference(TextBlock.ForegroundProperty, SystemColors.ControlDarkBrushKey);
        stack.Children.Add(credLabel);

        // Credential config panel
        var credPanel = new StackPanel { Margin = new Thickness(16, 0, 0, 0) };

        foreach (var credType in provider.AcceptedCredentials)
        {
            switch (credType)
            {
                case CredentialType.ApiKey:
                    credPanel.Children.Add(BuildApiKeySection(provider));
                    break;
                case CredentialType.BrowserCookies:
                    credPanel.Children.Add(BuildCookieImportSection(provider));
                    break;
                case CredentialType.OAuthToken:
                    credPanel.Children.Add(BuildOAuthSection(provider));
                    break;
            }
        }

        stack.Children.Add(credPanel);

        return new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(40, 40, 40)),
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(8),
            Margin = new Thickness(0, 0, 0, 6),
            Child = stack
        };
    }

    private StackPanel BuildApiKeySection(IProvider provider)
    {
        var panel = new StackPanel { Margin = new Thickness(0, 2, 0, 4) };

        var row = new DockPanel();

        var box = new PasswordBox
        {
            Width = 200,
            Margin = new Thickness(0, 0, 4, 0),
            Tag = $"apikey_{provider.ProviderId}"
        };
        DockPanel.SetDock(box, Dock.Left);
        row.Children.Add(box);

        var btn = new Button
        {
            Content = "Save",
            Width = 60,
            Tag = (provider.ProviderId, box)
        };
        btn.Click += OnSaveApiKey;
        row.Children.Add(btn);

        panel.Children.Add(row);
        return panel;
    }

    private StackPanel BuildCookieImportSection(IProvider provider)
    {
        var panel = new StackPanel { Margin = new Thickness(0, 2, 0, 4) };

        var domain = provider.ProviderId switch
        {
            "claude" => "claude.ai",
            "cursor" => "cursor.sh",
            _ => provider.ProviderId
        };

        var row = new DockPanel();

        var combo = new ComboBox
        {
            Width = 90,
            Margin = new Thickness(0, 0, 4, 0),
            ItemsSource = new[] { "Chrome", "Edge", "Firefox" },
            SelectedIndex = 0,
            Tag = $"browser_{provider.ProviderId}"
        };
        DockPanel.SetDock(combo, Dock.Left);
        row.Children.Add(combo);

        var btn = new Button
        {
            Content = "Import Cookies",
            Tag = (provider.ProviderId, domain, combo)
        };
        btn.Click += OnImportCookies;
        row.Children.Add(btn);

        panel.Children.Add(row);
        return panel;
    }

    private StackPanel BuildOAuthSection(IProvider provider)
    {
        var panel = new StackPanel { Margin = new Thickness(0, 2, 0, 4) };

        var btn = new Button
        {
            Content = "Authorize GitHub",
            Tag = provider.ProviderId
        };
        btn.Click += OnStartOAuth;
        panel.Children.Add(btn);

        return panel;
    }

    private void UpdateCredentialStatus(TextBlock statusBlock, IProvider provider)
    {
        var hasApiKey = _credentialStore.LoadCredential(provider.ProviderId, "ApiKey") != null;
        var hasCookies = _credentialStore.LoadCredential(provider.ProviderId, "BrowserCookies") != null;
        var hasOAuth = _credentialStore.LoadCredential(provider.ProviderId, "OAuthToken") != null;

        if (hasApiKey || hasCookies || hasOAuth)
        {
            statusBlock.Text = "Configured";
            statusBlock.Foreground = new SolidColorBrush(Color.FromRgb(120, 220, 160));
        }
        else
        {
            statusBlock.Text = "Not configured";
            statusBlock.Foreground = new SolidColorBrush(Color.FromRgb(180, 180, 180));
        }
    }

    private async void OnSaveApiKey(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.Tag is not (string providerId, PasswordBox box)) return;

        var key = box.Password;
        if (string.IsNullOrWhiteSpace(key)) return;

        _credentialStore.SaveCredential(providerId, "ApiKey", key);
        box.Clear();

        await _scheduler.RefreshOnceAsync();
        RefreshCredentialStatus(providerId);
    }

    private async void OnImportCookies(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.Tag is not (string providerId, string domain, ComboBox combo)) return;

        var browserName = combo.SelectedItem?.ToString() ?? "Chrome";
        if (!Enum.TryParse<BrowserType>(browserName, out var browserType)) return;

        try
        {
            var cookies = await CookieImportService.ImportAsync(browserType, domain, CancellationToken.None);
            if (cookies.Count == 0)
            {
                MessageBox.Show("No cookies found. Make sure you are logged in to the service in your browser.", "CodexBar");
                return;
            }

            // Store cookies as JSON
            var cookieDict = cookies.Select(c => new { c.Name, c.Value, c.Domain, c.Path }).ToList();
            var json = JsonSerializer.Serialize(cookieDict);
            _credentialStore.SaveCredential(providerId, "BrowserCookies", json);

            // Inject cookies into CursorProvider if applicable
            if (providerId == "cursor")
            {
                var cursorProvider = _registry.Get("cursor") as CursorProvider;
                cursorProvider?.SetCookies(cookies.Select(c => new CodexBar.Providers.Cursor.CookieData(c.Name, c.Value, c.Domain, c.Path)).ToList());
            }

            await _scheduler.RefreshOnceAsync();
            RefreshCredentialStatus(providerId);
            MessageBox.Show($"Imported {cookies.Count} cookies.", "CodexBar");
        }
        catch (IOException)
        {
            MessageBox.Show("Cannot access cookie database. Please close your browser and try again.", "CodexBar");
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Cookie import failed: {ex.Message}", "CodexBar");
        }
    }

    private async void OnStartOAuth(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.Tag is not string providerId) return;
        if (providerId != "copilot") return;

        btn.IsEnabled = false;
        btn.Content = "Authorizing...";

        try
        {
            var init = await CopilotDeviceFlow.StartFlowAsync(CancellationToken.None);

            // Show device code dialog
            var codeWindow = new Window
            {
                Title = "Authorize CodexBar",
                Width = 380,
                Height = 200,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = this,
                Background = new SolidColorBrush(Color.FromRgb(45, 45, 45)),
            };

            var panel = new StackPanel { Margin = new Thickness(16) };
            panel.Children.Add(new TextBlock
            {
                Text = "Enter this code in your browser:",
                Foreground = new SolidColorBrush(Colors.White),
                Margin = new Thickness(0, 0, 0, 8)
            });
            panel.Children.Add(new TextBlock
            {
                Text = init.UserCode,
                Foreground = new SolidColorBrush(Color.FromRgb(120, 220, 160)),
                FontSize = 24,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 8)
            });
            panel.Children.Add(new TextBlock
            {
                Text = init.VerificationUri,
                Foreground = new SolidColorBrush(Color.FromRgb(100, 150, 200)),
                HorizontalAlignment = HorizontalAlignment.Center,
            });
            codeWindow.Content = panel;
            codeWindow.Show();

            // Open browser
            Process.Start(new ProcessStartInfo(init.VerificationUri) { UseShellExecute = true });

            // Poll for token with 15-minute timeout
            using var cts = new CancellationTokenSource(TimeSpan.FromMinutes(15));
            var token = await CopilotDeviceFlow.PollForTokenAsync(init.DeviceCode, init.Interval, cts.Token);

            codeWindow.Close();

            if (token != null)
            {
                _credentialStore.SaveCredential(providerId, "OAuthToken", token);

                // Inject token into CopilotProvider
                var copilotProvider = _registry.Get("copilot") as CopilotProvider;
                if (copilotProvider != null) copilotProvider.SetOAuthToken(token);

                await _scheduler.RefreshOnceAsync();
                RefreshCredentialStatus(providerId);
                MessageBox.Show("GitHub authorization successful!", "CodexBar");
            }
            else
            {
                MessageBox.Show("Authorization timed out. Please try again.", "CodexBar");
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Authorization failed: {ex.Message}", "CodexBar");
        }
        finally
        {
            btn.IsEnabled = true;
            btn.Content = "Authorize GitHub";
        }
    }

    private void RefreshCredentialStatus(string providerId)
    {
        var provider = _registry.Get(providerId);
        if (provider == null) return;

        foreach (var child in ProvidersPanel.Children)
        {
            if (child is Border border && border.Child is StackPanel stack)
            {
                var header = stack.Children.OfType<DockPanel>().FirstOrDefault();
                if (header == null) continue;

                var toggle = header.Children.OfType<CheckBox>().FirstOrDefault(c => c.Tag as string == providerId);
                if (toggle == null) continue;

                var status = header.Children.OfType<TextBlock>().FirstOrDefault();
                if (status != null)
                    UpdateCredentialStatus(status, provider);
            }
        }
    }

    private void OnProviderToggled(object sender, RoutedEventArgs e)
    {
        if (sender is CheckBox cb && cb.Tag is string providerId)
        {
            if (cb.IsChecked == true)
            {
                _scheduler.EnableProvider(providerId);
                _credentialStore.SetProviderEnabled(providerId, true);
            }
            else
            {
                _scheduler.DisableProvider(providerId);
                _credentialStore.SetProviderEnabled(providerId, false);
            }
        }
    }

    private void OnRefreshIntervalChanged(object sender, SelectionChangedEventArgs e)
    {
        if (RefreshIntervalCombo.SelectedItem is ComboBoxItem item && item.Tag is string tag && int.TryParse(tag, out var minutes))
        {
            _scheduler.Interval = minutes == 0 ? TimeSpan.Zero : TimeSpan.FromMinutes(minutes);
        }
    }

    private void OnAutoStartChanged(object sender, RoutedEventArgs e)
    {
        if (AutoStartCheck.IsChecked == true)
            AutoStartHelper.Enable();
        else
            AutoStartHelper.Disable();
    }

    private void OnLinkClick(object sender, RequestNavigateEventArgs e)
    {
        Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
        e.Handled = true;
    }
}
