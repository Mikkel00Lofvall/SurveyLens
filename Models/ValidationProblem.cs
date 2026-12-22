using SurveyLens.Enums;
using SurveyLens.Services;

namespace SurveyLens.Models
{
    // One problem found in one response
    public class ValidationProblem
    {
        // 0-based question column, or -1 when the problem is about the whole row
        public int Column { get; set; }

        public ProblemKind Kind { get; set; }

        // The value involved (for invalid and duplicate values), otherwise empty
        public string Value { get; set; } = string.Empty;

        public string Message { get; set; } = string.Empty;

        // For contradictions: the other questions (0-based) that were answered but shouldn't have been
        public List<int> RelatedColumns { get; set; } = new();

        // Same problem in different rows gets the same key (value compared ignoring case and spacing)
        public string GroupKey => $"{Column}|{Kind}|{TextNormalizer.Normalize(Value)}" +
                                  (RelatedColumns.Count > 0 ? "|" + string.Join(",", RelatedColumns) : "");
    }
}
