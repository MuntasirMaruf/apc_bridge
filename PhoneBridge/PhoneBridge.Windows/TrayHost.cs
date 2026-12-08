using System;
using System.Windows;
// Namespace aliases let us use WinForms tray controls without colliding with WPF's Application class.
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

namespace PhoneBridge
{
    // "sealed" prevents subclassing; "IDisposable" guarantees native Windows icon handles are freed on exit.
    public sealed class TrayHost : IDisposable
    {
        private readonly Application _app;
        private Forms.NotifyIcon? _notifyIcon;
        private Forms.ContextMenuStrip? _contextMenu;
        private Forms.ToolStripMenuItem? _statusItem;
        private bool _disposed;

        public TrayHost(Application app)
        {
            _app = app;
        }

        // Create the tray icon and its right-click menu
        public void Initialize()
        {
            // Create an empty right-click popup menu container.
            _contextMenu = new Forms.ContextMenuStrip();

            _statusItem = new Forms.ToolStripMenuItem("Bluetooth: Not connected")
            {
                Enabled = false
            };

            var exitItem = new Forms.ToolStripMenuItem("Exit");
            exitItem.Click += (_, _) => _app.Shutdown();

            // Put the rows into the right-click menu from top to bottom
            _contextMenu.Items.Add(_statusItem);
            _contextMenu.Items.Add(new Forms.ToolStripSeparator());
            _contextMenu.Items.Add(exitItem);

            // Create the tray icon, attach the right-click menu to it, and show it in the Windows taskbar.
            _notifyIcon = new Forms.NotifyIcon
            {
                Icon = Drawing.SystemIcons.Application, // Picture shown in tray
                Text = "PhoneBridge",                   // Text box shown when you rest your mouse on the icon
                ContextMenuStrip = _contextMenu,        // Connects the right-click menu built above to this icon
                Visible = true                          // Turns the icon ON so Windows shows it in the tray
            };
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
