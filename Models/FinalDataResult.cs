namespace SurveyLens.Models
{
    // The cleaned dataset as it will be saved: which responses are kept and what each answer cell holds
    public class FinalDataResult
    {
        // Kept responses: entry id -> final cell text per question
        public Dictionary<Guid, List<string>> Answers { get; } = new();

        // Responses left out because no answers were left
        public List<Guid> EmptyResponses { get; } = new();

        // Responses left out because they answered fewer questions than the minimum
        public List<Guid> TooFewAnswers { get; } = new();

        public List<HiddenAnswer> HiddenAnswers { get; } = new();

        public int KeptCount => Answers.Count;
    }
}
