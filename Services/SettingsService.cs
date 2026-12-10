using System.Text.Json;
using SurveyLens.Models;

namespace SurveyLens.Services
{
    // Loads and saves the app settings (settings.json in the app's data folder)
    public class SettingsService
    {
        private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

        private readonly string _path = Path.Combine(FileSystem.Current.AppDataDirectory, "settings.json");

        public AppSettings Settings { get; private set; }

        // Raised after a setting changes, so the layout can update
        public event Action? Changed;

        public SettingsService()
        {
            Settings = Load();
        }

        public void SetLightMode(bool lightMode)
        {
            Settings.LightMode = lightMode;
            Save();
            Changed?.Invoke();
        }

        private AppSettings Load()
        {
            try
            {
                if (File.Exists(_path))
                    return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(_path)) ?? new AppSettings();
            }
            catch (Exception)
            {
                // A damaged settings file shouldn't stop the app; fall back to the defaults
            }

            return new AppSettings();
        }

        private void Save()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            File.WriteAllText(_path, JsonSerializer.Serialize(Settings, JsonOptions));
        }
    }
}
