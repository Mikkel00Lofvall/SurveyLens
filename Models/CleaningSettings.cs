namespace SurveyLens.Models
{
    // Rules applied when the cleaned dataset is made
    public class CleaningSettings
    {
        // Responses that answered fewer questions than this are left out (1 = only completely empty ones)
        public int MinAnsweredQuestions { get; set; } = 1;

        // Answers chosen by fewer respondents than this are hidden, so nobody can be recognised by a rare answer (1 = off)
        public int MinRespondentsPerAnswer { get; set; } = 5;

        // Remove date/time columns (when a response was started, finished, changed) so nobody can be traced by time
        public bool RemoveDateColumns { get; set; } = true;

        // Remove columns with names or email addresses, so the data can't be linked to a person
        public bool RemovePersonalColumns { get; set; } = true;

        // Put the responses in random order and number them again, so the order people answered in is hidden
        public bool ShuffleResponses { get; set; } = true;
    }
}
