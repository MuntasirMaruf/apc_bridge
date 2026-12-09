using System;
using System.Threading;
using System.Windows;

namespace PhoneBridge
{
    public partial class App : Application
    {
        // Unique OS-wide lock name scoped to the current Windows user session ("Local\").
        private const string SingleInstanceMutexName = @"Local\PhoneBridge_SingleInstance_Mutex";

        private Mutex? _instanceMutex;
        private SettingsStore? _settingsStore;
        private TrayHost? _trayHost;

        // Application Startup
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // Try to claim the single-instance lock; createdNew is true only for the first copy.
            _instanceMutex = new Mutex(
                initiallyOwned: true,
                name: SingleInstanceMutexName,
                out bool createdNew);

            if (!createdNew)
            {
                // Another copy of PhoneBridge is already running: release handle and exit quietly.
                _instanceMutex.Dispose();
                _instanceMutex = null;
                Shutdown(0);
                return;
            }

            // Create settings storage first, then pass it into the tray controller.
            _settingsStore = new SettingsStore();
            _trayHost = new TrayHost(this, _settingsStore);
            _trayHost.Initialize();
        }

        // Application Shutdown & Cleanup
        protected override void OnExit(ExitEventArgs e)
        {
            // Remove the tray icon immediately so Windows does not leave a ghost icon.
            _trayHost?.Dispose();
            _trayHost = null;

            // Release the single-instance lock so PhoneBridge can be launched again later.
            if (_instanceMutex is not null)
            {
                _instanceMutex.ReleaseMutex();
                _instanceMutex.Dispose();
                _instanceMutex = null;
            }

            base.OnExit(e);
        }
    }
}
