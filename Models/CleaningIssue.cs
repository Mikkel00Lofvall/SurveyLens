using SurveyLens.Enums;

namespace SurveyLens.Models
{
    // One problem in one question column, and the rows where it appears
    public class CleaningIssue
    {
        // 0-based question column, or -1 when the problem is about the whole row
        public int Column { get; set; }
        public string QuestionText { get; set; } = string.Empty;

        public ProblemKind Kind { get; set; }

        // The value involved (for invalid and duplicate values), otherwise empty
        public string Value { get; set; } = string.Empty;

        // For contradictions: the other questions (0-based) that were answered but shouldn't have been
        public List<int> RelatedColumns { get; set; } = new();

        // Matches ValidationProblem.GroupKey
        public string GroupKey { get; set; } = string.Empty;

        // Indexes into the entries list (0-based)
        public List<int> EntryIndexes { get; set; } = new();

        // Only invalid values can be removed or replaced; every problem can be allowed
        public bool CanBeEdited => Kind == ProblemKind.InvalidValue;
    }
}
