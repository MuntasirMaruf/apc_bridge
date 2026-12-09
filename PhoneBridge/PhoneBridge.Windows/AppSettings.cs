using System;
using System.Collections.Generic;
using System.Text;

namespace PhoneBridge
{
    // "sealed" means no other class inherits from this simple settings data container.
    public sealed class AppSettings
    {
        // Unique Windows DeviceInformation.Id for the chosen paired Android phone.
        public string? SelectedDeviceId { get; set; }

        // Friendly Bluetooth name (e.g., "Redmi Note 13") shown in menus even if offline.
        public string? SelectedDeviceName { get; set; }
    }
}
