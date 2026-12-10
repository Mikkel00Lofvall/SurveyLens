namespace SurveyLens.Models
{
    // One bar in a question chart: an answer and how many respondents gave it
    public class ChartBar
    {
        public string Label { get; set; } = string.Empty;
        public int Count { get; set; }

        // Share of the respondents who answered the question, 0-100
        public double Percent { get; set; }

        // True for grouped bars such as "Other" or the folded tail of a free-text question
        public bool IsGroup { get; set; }
    }
}
