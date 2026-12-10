namespace SurveyLens.Models
{
    // What saving the cleaned file produced
    public class CleanedFileResult
    {
        public string FilePath { get; set; } = string.Empty;
        public List<SensitiveColumn> RemovedColumns { get; set; } = new();
    }
}
