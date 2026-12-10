namespace SurveyLens.Models
{
    // An answer that was left out of the cleaned data because too few respondents chose it
    public class HiddenAnswer
    {
        public int Column { get; set; }
        public string Value { get; set; } = string.Empty;
        public int Count { get; set; }
    }
}
