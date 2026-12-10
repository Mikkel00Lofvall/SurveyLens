using System.Text.Json.Serialization;

namespace SurveyLens.Models
{
    // App-wide preferences, saved as settings.json in the app's data folder
    public class AppSettings
    {
        [JsonPropertyName("lightmode")]
        public bool LightMode { get; set; } = true;
    }
}
