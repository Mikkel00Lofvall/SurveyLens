namespace SurveyLens.Models
{
    // A table of groups (rows) by answers (columns): the share of each group that gave each answer
    public class CrossTable
    {
        public List<string> Categories { get; set; } = new();
        public List<CrossTableRow> Rows { get; set; } = new();

        // Groups left out because fewer than MinRespondents answered
        public int HiddenRows { get; set; }
        public int MinRespondents { get; set; }

        // Respondents could choose several answers, so a row can add up to more than 100%
        public bool MultipleAnswers { get; set; }

        // A respondent can be in several rows (the rows come from a question with several answers)
        public bool RowsOverlap { get; set; }
    }

    public class CrossTableRow
    {
        public string Label { get; set; } = string.Empty;
        public string Detail { get; set; } = string.Empty;

        // Respondents in this group who answered the question shown (or answers, for pooled rows)
        public int Respondents { get; set; }
        public List<CrossTableCell> Cells { get; set; } = new();
    }

    public class CrossTableCell
    {
        public int Count { get; set; }
        public double Percent { get; set; }

        // Hidden because so few respondents are behind it that they could be recognised
        public bool Suppressed { get; set; }
    }
}
