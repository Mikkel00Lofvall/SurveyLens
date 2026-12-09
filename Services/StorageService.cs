using SurveyLens.Models;

namespace SurveyLens.Services
{
    public class StorageService
    {
        public string _ActiveDatasetFilePath = string.Empty;
        public List<AskedQuestion> _Questions { get; set; } = new List<AskedQuestion>();


        public void SetActiveDatasetFilePath(string filePath)
        {
            _ActiveDatasetFilePath = filePath;
        }

        public string GetActiveDatasetFilePath()
        {
            return _ActiveDatasetFilePath;
        }

        public List<AskedQuestion> GetQuestions()
        {
            return _Questions;
        }
    
        public void AddQuestion(AskedQuestion question)
        {
            _Questions.Add(question);
        }

        public void RemoveQuestion(AskedQuestion question)
        {
            _Questions.Remove(question);
        }
    }
}