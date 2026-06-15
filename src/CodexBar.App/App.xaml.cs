using System.IO;
using System.Windows;
using CodexBar.App.Tray;
using CodexBar.Core.Providers;
using CodexBar.Core.Storage;

namespace CodexBar.App;

public sealed partial class App : Application, IDisposable
{
    private TrayIconController? _trayController;
    private Mutex? _singleInstanceMutex;
    private bool _ownsMutex;
    private CredentialStore? _credentialStore;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _singleInstanceMutex = new Mutex(true, "CodexBar_SingleInstance", out var createdNew);
        _ownsMutex = createdNew;
        if (!createdNew)
        {
            Shutdown();
            return;
        }

        var dataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "CodexBar");
        Directory.CreateDirectory(dataDir);

        var dbPath = Path.Combine(dataDir, "credentials.db");
        _credentialStore = new CredentialStore(dbPath);

        var store = new UsageStore();
        var registry = new ProviderRegistry();
        registry.DiscoverAndRegister(typeof(CodexBar.Providers.Claude.ClaudeProvider).Assembly);

        var scheduler = new RefreshScheduler(registry, store);

        // Restore previously enabled providers
        foreach (var provider in registry.All)
        {
            if (_credentialStore.IsProviderEnabled(provider.ProviderId))
                scheduler.EnableProvider(provider.ProviderId);
        }

        _trayController = new TrayIconController(store, scheduler, registry, _credentialStore);
        _trayController.Initialize();

        scheduler.Start();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _trayController?.Dispose();
        _credentialStore?.Dispose();
        // ReleaseMutex throws ApplicationException if this thread doesn't own the mutex — which
        // is the case in the !createdNew (already-running) branch, where we Shutdown() early.
        if (_ownsMutex)
            _singleInstanceMutex?.ReleaseMutex();
        _singleInstanceMutex?.Dispose();
        base.OnExit(e);
    }

    public void Dispose()
    {
        _trayController?.Dispose();
        _credentialStore?.Dispose();
        // ReleaseMutex throws ApplicationException if this thread doesn't own the mutex — which
        // is the case in the !createdNew (already-running) branch, where we Shutdown() early.
        if (_ownsMutex)
            _singleInstanceMutex?.ReleaseMutex();
        _singleInstanceMutex?.Dispose();
    }
}
