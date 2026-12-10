namespace SurveyLens.Models
{
    // Everything needed to draw the chart for one survey question
    public class QuestionChart
    {
        public int Number { get; set; }
        public string QuestionText { get; set; } = string.Empty;
        public bool AllowMultipleAnswers { get; set; }
        public bool IsFreeText { get; set; }

        public int AnsweredCount { get; set; }

        public List<ChartBar> Bars { get; set; } = new();

        // Answers left out of the chart because fewer than MinRespondents chose them
        public int HiddenBarCount { get; set; }
        public int MinRespondents { get; set; } = 1;

        // The respondents' own texts behind the "Other" bar
        public List<string> OtherTexts { get; set; } = new();
    }
}
