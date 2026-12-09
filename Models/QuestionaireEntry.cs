using SurveyLens.Services;

namespace SurveyLens.Models
{
    public class QuestionaireEntry
    {
        private static readonly char[] Separators = { ';' };

        public Guid Id { get; set; } = Guid.NewGuid();

        // One value per question column, in the same order as the questions
        public List<string> Answers { get; set; } = new();

        public bool IsValid { get; private set; } = true;

        public string Comment { get; private set; } = string.Empty;

        // Free text typed in "Other" answers, keyed by column index (0-based)
        public Dictionary<int, string> OtherAnswers { get; private set; } = new();

        public void Validate(List<AskedQuestion> questions)
        {
            // Reset so Validate can be called more than once
            var errors = new List<string>();
            OtherAnswers = new Dictionary<int, string>();

            if (Answers.Count != questions.Count)
            {
                errors.Add($"Row has {Answers.Count} answers but there are {questions.Count} questions.");
            }

            int count = Math.Min(Answers.Count, questions.Count);

            for (int i = 0; i < count; i++)
            {
                AskedQuestion question = questions[i];

                // Free-text question (no predefined answers): accept anything
                if (question.PossibleAnswers == null || question.PossibleAnswers.Count == 0)
                    continue;

                // "ChatGPT;Claude;" -> ["ChatGPT", "Claude"]
                List<string> selected = SplitAnswers(Answers[i]);

                if (selected.Count == 0)
                {
                    errors.Add($"Column {i + 1}: no answer for '{question.Text}'.");
                    continue;
                }

                // Same option ticked twice, e.g. "Claude;claude;"
                var duplicates = selected.GroupBy(TextNormalizer.Normalize)
                                         .Where(g => g.Count() > 1)
                                         .Select(g => g.Key);
                foreach (var dup in duplicates)
                {
                    errors.Add($"Column {i + 1}: '{dup}' appears more than once.");
                }

                // Split into known options and everything else
                var known = selected.Where(a => IsPossibleAnswer(question, a)).ToList();
                var unknown = selected.Where(a => !IsPossibleAnswer(question, a)).ToList();

                if (question.AllowOtherAnswer)
                {
                    // Unmatched pieces are the respondent's own "Other" text.
                    // Joined back together in case the text itself contained a ';'
                    if (unknown.Count > 0)
                    {
                        OtherAnswers[i] = string.Join(";", unknown);
                    }

                    int answerCount = known.Count + (unknown.Count > 0 ? 1 : 0);
                    if (!question.AllowMultipleAnswers && answerCount > 1)
                    {
                        errors.Add($"Column {i + 1}: '{question.Text}' allows only one answer.");
                    }
                }
                else
                {
                    if (!question.AllowMultipleAnswers && selected.Count > 1)
                    {
                        errors.Add($"Column {i + 1}: '{question.Text}' allows only one answer, got {selected.Count}: {string.Join(", ", selected)}.");
                    }

                    foreach (string answer in unknown)
                    {
                        errors.Add($"Column {i + 1}: '{answer}' is not a valid answer for '{question.Text}'.");
                    }
                }
            }

            IsValid = errors.Count == 0;
            Comment = string.Join(Environment.NewLine, errors);
        }

        private static List<string> SplitAnswers(string? cell) =>
            (cell ?? string.Empty)
                .Split(Separators, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList();

        private static bool IsPossibleAnswer(AskedQuestion question, string answer) =>
            question.PossibleAnswers.Any(p => TextNormalizer.AreEqual(p.Text, answer));
    }
}