namespace SurveyLens.Models
{
    // A rule between questions: when this answer is given, the other questions must not be answered.
    // Example: "Never" to "how often do you use AI" rules out any answer to "which tools do you use".
    public class AnswerConflict
    {
        // The answer to the question the rule belongs to
        public string Answer { get; set; } = string.Empty;

        // Text of the questions that must be left unanswered when the answer above is given
        public List<string> ExcludesQuestions { get; set; } = new();
    }
}
