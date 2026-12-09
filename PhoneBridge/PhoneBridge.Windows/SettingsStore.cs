using System;
using System.IO;
using System.Text.Json;

namespace PhoneBridge
{
    public sealed class SettingsStore
    {
        // Indented JSON makes settings.json easy for you to inspect in Notepad.
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true
        };

        private readonly string _settingsFolder;

        public string SettingsFilePath { get; }

        // Compute %LocalAppData%\PhoneBridge\settings.json
        public SettingsStore()
        {
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            _settingsFolder = Path.Combine(localAppData, "PhoneBridge");
            SettingsFilePath = Path.Combine(_settingsFolder, "settings.json");
        }

        // Load Settings Safely (Never Crash on Missing/Bad File)
        public AppSettings Load()
        {
            try
            {
                if (!File.Exists(SettingsFilePath))
                {
                    return new AppSettings();
                }

                string json = File.ReadAllText(SettingsFilePath);
                return JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? new AppSettings();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
            {
                return new AppSettings();
            }
        }

        // Save Settings to Disk
        public void Save(AppSettings settings)
        {
            // Create the folder if this is the very first save.
            Directory.CreateDirectory(_settingsFolder);

            string json = JsonSerializer.Serialize(settings, JsonOptions);
            File.WriteAllText(SettingsFilePath, json);
        }
    }
}
