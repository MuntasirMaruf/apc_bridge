using System;
using System.Threading.Tasks;
using System.Windows;
using Windows.Devices.Bluetooth;

using Windows.Devices.Enumeration;

// Namespace aliases let us use WinForms tray controls without colliding with WPF's Application class.
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

namespace PhoneBridge
{
    // "sealed" prevents subclassing; "IDisposable" guarantees native Windows icon handles are freed on exit.
    public sealed class TrayHost : IDisposable
    {
        private readonly Application _app;
        private readonly SettingsStore _settingsStore;
        private AppSettings _settings;
        private Forms.NotifyIcon? _notifyIcon;
        private Forms.ContextMenuStrip? _contextMenu;
        private Forms.ToolStripMenuItem? _statusItem;
        private Forms.ToolStripMenuItem? _phoneMenuItem;
        private bool _isRefreshingPhones;
        private bool _disposed;


        public TrayHost(Application app, SettingsStore settingsStore)
        {
            _app = app;
            _settingsStore = settingsStore;
            _settings = _settingsStore.Load();
        }


        // Create the tray icon and its right-click menu
        // Build Tray Menu & Restore Saved Phone Name
        public void Initialize()
        {
            // Create an empty right-click popup menu container.
            _contextMenu = new Forms.ContextMenuStrip();

            string initialStatus = string.IsNullOrWhiteSpace(_settings.SelectedDeviceName)
                ? "Phone: Not selected"
                : $"Phone: {_settings.SelectedDeviceName} (Saved)";

            _statusItem = new Forms.ToolStripMenuItem("Bluetooth: Not connected")
            {
                Enabled = false
            };

            _phoneMenuItem = new Forms.ToolStripMenuItem("Select Paired Phone");
            _phoneMenuItem.DropDownItems.Add(new Forms.ToolStripMenuItem("Loading paired devices...") { Enabled = false });
            // Refresh the device list whenever you hover/open the submenu.
            _phoneMenuItem.DropDownOpening += OnPhoneMenuDropDownOpening;

            var exitItem = new Forms.ToolStripMenuItem("Exit");
            exitItem.Click += (_, _) => _app.Shutdown();

            // Put the rows into the right-click menu from top to bottom
            _contextMenu.Items.Add(_statusItem);
            _contextMenu.Items.Add(_phoneMenuItem);
            _contextMenu.Items.Add(new Forms.ToolStripSeparator());
            _contextMenu.Items.Add(exitItem);

            // Create the tray icon, attach the right-click menu to it, and show it in the Windows taskbar.
            // Registers and displays the icon in the Windows System Tray (Win32 Shell_NotifyIcon).
            _notifyIcon = new Forms.NotifyIcon
            {
                Icon = Drawing.SystemIcons.Application, // Picture shown in tray
                Text = "PhoneBridge",                   // Text box shown when you rest your mouse on the icon
                ContextMenuStrip = _contextMenu,        // Connects the right-click menu built above to this icon
                Visible = true                          // Turns the icon ON so Windows shows it in the tray
            };

            UpdateStatus(initialStatus);

            // Preload paired Bluetooth devices in the background right away.
            _ = RefreshPairedPhonesAsync();
        }


        // Query Windows for Paired Bluetooth Devices 
        private async void OnPhoneMenuDropDownOpening(object? sender, EventArgs e)
        {
            await RefreshPairedPhonesAsync();
        }

        private async Task RefreshPairedPhonesAsync()
        {
            if (_disposed || _isRefreshingPhones || _phoneMenuItem is null)
            {
                return;
            }

            _isRefreshingPhones = true;

            try
            {
                // Ask Windows for all paired Bluetooth devices without blocking the UI thread.
                string selector = BluetoothDevice.GetDeviceSelectorFromPairingState(true);
                DeviceInformationCollection devices = await DeviceInformation.FindAllAsync(selector);

                if (_disposed || _phoneMenuItem is null)
                {
                    return;
                }

                // Clear old items and rebuild the submenu on the UI thread.
                _phoneMenuItem.DropDownItems.Clear();

                if (devices.Count == 0)
                {
                    _phoneMenuItem.DropDownItems.Add(
                        new Forms.ToolStripMenuItem("No paired Bluetooth devices found") { Enabled = false });
                }
                else
                {
                    foreach (DeviceInformation device in devices)
                    {
                        string id = device.Id;
                        string name = string.IsNullOrWhiteSpace(device.Name) ? "Unnamed Device" : device.Name;
                        bool isSelected = string.Equals(id, _settings.SelectedDeviceId, StringComparison.Ordinal);

                        var deviceItem = new Forms.ToolStripMenuItem(name)
                        {
                            Checked = isSelected
                        };
                        deviceItem.Click += (_, _) => SelectPhone(id, name);

                        _phoneMenuItem.DropDownItems.Add(deviceItem);
                    }
                }

                _phoneMenuItem.DropDownItems.Add(new Forms.ToolStripSeparator());
                var refreshItem = new Forms.ToolStripMenuItem("Refresh Device List");
                refreshItem.Click += async (_, _) => await RefreshPairedPhonesAsync();
                _phoneMenuItem.DropDownItems.Add(refreshItem);
            }
            catch (Exception ex)
            {
                if (_disposed || _phoneMenuItem is null)
                {
                    return;
                }

                _phoneMenuItem.DropDownItems.Clear();
                _phoneMenuItem.DropDownItems.Add(
                    new Forms.ToolStripMenuItem($"Bluetooth error: {ex.Message}") { Enabled = false });
            }
            finally
            {
                _isRefreshingPhones = false;
            }
        }

        // Save Selected Phone to settings.json
        private void SelectPhone(string deviceId, string deviceName)
        {
            _settings.SelectedDeviceId = deviceId;
            _settings.SelectedDeviceName = deviceName;
            _settingsStore.Save(_settings);

            UpdateStatus($"Phone: {deviceName} (Saved)");
            _ = RefreshPairedPhonesAsync();
        }


        // Change the status text inside the right-click menu and the mouse-hover popup
        public void UpdateStatus(string statusText)
        {
            // If the app is already closing or the tray icon hasn't been created yet, stop here so nothing crashes.
            if (_disposed || _notifyIcon is null || _statusItem is null)
            {
                return;
            }

            // Change the top grayed-out text line inside the right-click menu.
            _statusItem.Text = statusText;

            // Build the mouse-hover text. Windows crashes if this text is 64+ letters long, so cut it off at 63 letters.
            string tooltip = $"PhoneBridge - {statusText}";
            _notifyIcon.Text = tooltip.Length > 63 ? tooltip[..63] : tooltip;
        }

        // Remove the tray icon and right-click menu from Windows when closing the app
        public void Dispose()
        {
            // If this cleanup already ran once, stop here so we don't try to delete the same icon twice.
            if (_disposed)
            {
                return;
            }

            _disposed = true; // Remember that cleanup has started.

            if (_phoneMenuItem is not null)
            {
                _phoneMenuItem.DropDownOpening -= OnPhoneMenuDropDownOpening;
            }

            if (_notifyIcon is not null)
            {
                _notifyIcon.Visible = false; // Hide the icon from the Windows taskbar right away (prevents a stuck icon).
                _notifyIcon.Dispose();       // Tell Windows to delete the tray icon completely.
                _notifyIcon = null;          // Clear this variable so it no longer uses memory.
            }

            if (_contextMenu is not null)
            {
                _contextMenu.Dispose();      // Tell Windows to delete the right-click popup menu completely.
                _contextMenu = null;         // Clear this variable too.
            }
        }
    }
}
