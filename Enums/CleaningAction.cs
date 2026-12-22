namespace SurveyLens.Enums
{
    // What the user can do about a problem on the cleaning page
    public enum CleaningAction
    {
        // Remove an invalid value from the cell
        Remove,

        // Replace an invalid value with another answer
        Replace,

        // Fill in an answer where the cell is empty
        FillIn,

        // Remove repeated values from a cell, keeping one of each
        RemoveDuplicates,

        // Keep only the chosen answer, for single-answer questions with several answers
        KeepOne,

        // Empty the whole cell (the question counts as not answered)
        Clear,

        // Accept an empty answer: the question counts as not answered
        LeaveEmpty,

        // Empty the answers that contradict this answer, keeping this answer
        ClearRelated,

        // Keep the data as it is and accept the problem
        Allow,

        // Leave the whole response out of the cleaned file
        Exclude
    }
}
