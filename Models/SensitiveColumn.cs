using System.Text.Json.Serialization;
using SurveyLens.Enums;

namespace SurveyLens.Models
{
    // A column that could identify a respondent (when they answered, their name or email)
    public class SensitiveColumn
    {
        public int Column { get; set; }
        public string Header { get; set; } = string.Empty;

        [JsonConverter(typeof(JsonStringEnumConverter))]
        public SensitiveColumnKind Kind { get; set; }

        public string Label => string.IsNullOrEmpty(Header) ? $"column {Column}" : $"\"{Header}\"";
    }
}
