namespace SurveyLens.Models
{
    // Documents how one cleaned file was made: from which raw file, with which settings and steps, and the data quality
    public class CleaningLog
    {
        public DateTime CreatedAt { get; set; }
        public string RawFileName { get; set; } = string.Empty;
        public string CleanedFileName { get; set; } = string.Empty;
        public CleaningSettings Settings { get; set; } = new();

        // What the operator did on the cleaning page, in order
        public List<string> Steps { get; set; } = new();

        public List<SensitiveColumn> RemovedColumns { get; set; } = new();
        public DataQualityReport Quality { get; set; } = new();
    }
}
