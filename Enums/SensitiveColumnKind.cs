namespace SurveyLens.Enums
{
    // Why a column outside the questions is removed from the cleaned file
    public enum SensitiveColumnKind
    {
        DateTime,
        Personal,

        // A response number (e.g. "ID") that follows the order people answered in: renumbered, not removed
        Identifier
    }
}
