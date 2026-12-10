namespace SurveyLens.Models
{
    // Respondents grouped by their combination of answers to a few chosen questions
    public class ProfileResult
    {
        public List<int> Questions { get; set; } = new();
        public List<RespondentProfile> Profiles { get; set; } = new();

        // Respondents who answered all chosen questions
        public int Classified { get; set; }

        // Respondents who skipped one of the chosen questions (or gave several answers)
        public int NotClassified { get; set; }

        // Combinations with too few respondents, and those respondents; gathered in one group if that is big enough
        public int SmallCombinations { get; set; }
        public int SmallCombinationRespondents { get; set; }

        public int MinRespondents { get; set; }
    }

    public class RespondentProfile
    {
        public string Name { get; set; } = string.Empty;

        // The answer to each chosen question; empty for the group of small combinations
        public List<string> Answers { get; set; } = new();
        public bool IsCombinedSmallGroups { get; set; }
        public List<QuestionaireEntry> Members { get; set; } = new();
        public int Count => Members.Count;
    }
}
