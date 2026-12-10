namespace SurveyLens.Models
{
    // What was read from a survey Excel file
    public class ExcelReadResult
    {
        // The header of each question column, in question order (empty when the column is missing)
        public List<string> Headers { get; set; } = new();

        // Headers of columns after the last question; their contents are ignored
        public List<string> ExtraHeaders { get; set; } = new();

        // Number of questions that have no column in the sheet
        public int MissingColumns { get; set; }

        public List<QuestionaireEntry> Entries { get; set; } = new();
    }
}
