using SurveyLens.Models;

namespace SurveyLens.Services
{
    public class StorageService
    {
        private string _ActiveDatasetFilePath = string.Empty;
        private string _CleanedDatasetFilePath = string.Empty;
        private List<AskedQuestion> _Questions { get; set; } = new List<AskedQuestion>();

        private List<QuestionaireEntry> _QuestionaireEntries = new List<QuestionaireEntry>();

        // Problems the user has accepted on the cleaning page, as "entryId|problem group key"
        private readonly HashSet<string> _AllowedProblems = new();

        // Responses the user has left out of the cleaned file
        private readonly HashSet<Guid> _ExcludedEntries = new();

        // What was done on the cleaning page, kept while moving between pages
        private readonly List<string> _CleaningLog = new();

        public List<string> GetCleaningLog() => _CleaningLog;

        // Settings for the final dataset; kept when the dataset or questions change
        private readonly CleaningSettings _CleaningSettings = new();

        public CleaningSettings GetCleaningSettings() => _CleaningSettings;

        // Raised whenever something changes that decides which steps can be opened
        public event Action? Changed;

        public void NotifyChanged() => Changed?.Invoke();

        public List<QuestionaireEntry> GetQuestionaireEntries()
        {
            return _QuestionaireEntries;
        }

        public void SetQuestionaireEntries(List<QuestionaireEntry> questionaireEntries)
        {
            _QuestionaireEntries = questionaireEntries;

            // Allowances, exclusions and the cleaned file belong to the previous set of entries
            _AllowedProblems.Clear();
            _ExcludedEntries.Clear();
            _CleaningLog.Clear();
            _CleanedDatasetFilePath = string.Empty;
            NotifyChanged();
        }

        // Call when the dataset or the questions change: validation and cleaning have to be done again
        public void ResetResults() => SetQuestionaireEntries(new List<QuestionaireEntry>());

        public HashSet<string> GetAllowedProblems()
        {
            return _AllowedProblems;
        }

        public HashSet<Guid> GetExcludedEntries()
        {
            return _ExcludedEntries;
        }

        public void SetActiveDatasetFilePath(string filePath)
        {
            _ActiveDatasetFilePath = filePath;
            NotifyChanged();
        }

        public string GetActiveDatasetFilePath()
        {
            return _ActiveDatasetFilePath;
        }

        public void SetCleanedDatasetFilePath(string filePath)
        {
            _CleanedDatasetFilePath = filePath;
            NotifyChanged();
        }

        public string GetCleanedDatasetFilePath()
        {
            return _CleanedDatasetFilePath;
        }

        public List<AskedQuestion> GetQuestions()
        {
            return _Questions;
        }

        public void AddQuestion(AskedQuestion question)
        {
            _Questions.Add(question);
            NotifyChanged();
        }

        public void RemoveQuestion(AskedQuestion question)
        {
            _Questions.Remove(question);
            NotifyChanged();
        }

        // Which steps can be opened right now
        public bool CanOpenValidation => !string.IsNullOrEmpty(_ActiveDatasetFilePath) && _Questions.Count > 0;
        public bool CanOpenCleaning => _QuestionaireEntries.Count > 0;
        public bool CanOpenCharts => !string.IsNullOrEmpty(_CleanedDatasetFilePath) && File.Exists(_CleanedDatasetFilePath);
    }
}
