namespace SurveyLens.Models
{
    // How accurate and complete the data was when it was uploaded, and how much cleaning changed it
    public class DataQualityReport
    {
        public int QuestionCount { get; set; }

        // Responses
        public int ResponsesReceived { get; set; }
        public int ResponsesKept { get; set; }
        public int ResponsesExcluded { get; set; }
        public int ResponsesEmpty { get; set; }
        public int ResponsesTooFewAnswers { get; set; }

        // Answer cells as uploaded (responses x questions)
        public int CellsTotal { get; set; }
        public int CellsAnswered { get; set; }
        public int CellsInvalid { get; set; }

        // Problems found when the data was uploaded, by kind (a response can have several)
        public Dictionary<string, int> ProblemsAtUpload { get; set; } = new();
        public int ProblemsAllowed { get; set; }

        // Cleaning: answer cells in the kept responses that differ from the upload, and answers hidden for anonymity
        public int CellsInKeptResponses { get; set; }
        public int CellsChanged { get; set; }
        public int AnswersHidden { get; set; }

        public List<QuestionQuality> Questions { get; set; } = new();

        // Share of answer cells that have an answer
        public double Completeness => Percent(CellsAnswered, CellsTotal);

        // Share of given answers that passed validation (a known option, right number of answers, no duplicates)
        public double Accuracy => Percent(CellsAnswered - CellsInvalid, CellsAnswered);

        public double ChangedShare => Percent(CellsChanged, CellsInKeptResponses);
        public double ResponsesKeptShare => Percent(ResponsesKept, ResponsesReceived);

        private static double Percent(int part, int whole) => whole == 0 ? 0 : Math.Round(100.0 * part / whole, 1);
    }

    public class QuestionQuality
    {
        public int Number { get; set; }
        public string Text { get; set; } = string.Empty;
        public int AnsweredAtUpload { get; set; }
        public int InvalidAtUpload { get; set; }
        public int AnsweredInCleaned { get; set; }
        public int Changed { get; set; }
        public int HiddenAnswers { get; set; }
    }
}
