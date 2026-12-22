namespace SurveyLens.Enums
{
    // The kinds of problems validation can find in a response
    public enum ProblemKind
    {
        // The row has a different number of answer columns than there are questions
        WrongAnswerCount,

        // A question with answer options was left empty
        NoAnswer,

        // The same option was ticked more than once in one cell
        DuplicateAnswer,

        // Several answers to a question that only allows one
        TooManyAnswers,

        // A value that is not one of the question's answer options
        InvalidValue,

        // The respondent gave an answer that puts them outside the survey's target group
        OutOfScope,

        // An answer rules out answers to other questions, but those were answered anyway
        Contradiction
    }
}
