using SurveyLens.Enums;
using SurveyLens.Services;

namespace SurveyLens.Models
{
    public class QuestionaireEntry
    {
        private static readonly char[] Separators = { ';' };

        public Guid Id { get; set; } = Guid.NewGuid();

        // 1-based row number in the source Excel sheet (empty rows are skipped when reading)
        public int SourceRow { get; set; }

        // One value per question column, in the same order as the questions
        public List<string> Answers { get; set; } = new();

        public bool IsValid => Problems.Count == 0;

        // Everything wrong with this response, found by Validate
        public List<ValidationProblem> Problems { get; private set; } = new();

        public string Comment => string.Join(Environment.NewLine, Problems.Select(p => p.Message));

        // Free text typed in "Other" answers, keyed by column index (0-based)
        public Dictionary<int, string> OtherAnswers { get; private set; } = new();

        public void Validate(List<AskedQuestion> questions)
        {
            // Reset so Validate can be called more than once
            var problems = new List<ValidationProblem>();
            OtherAnswers = new Dictionary<int, string>();

            void Add(int column, ProblemKind kind, string message, string value = "") =>
                problems.Add(new ValidationProblem { Column = column, Kind = kind, Value = value, Message = message });

            if (Answers.Count != questions.Count)
            {
                Add(-1, ProblemKind.WrongAnswerCount, $"Row has {Answers.Count} answers but there are {questions.Count} questions.");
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
                    Add(i, ProblemKind.NoAnswer, $"Column {i + 1}: no answer for '{question.Text}'.");
                    continue;
                }

                // Same option ticked twice, e.g. "Claude;claude;"
                var duplicates = selected.GroupBy(TextNormalizer.Normalize)
                                         .Where(g => g.Count() > 1)
                                         .Select(g => g.First());
                foreach (var dup in duplicates)
                {
                    Add(i, ProblemKind.DuplicateAnswer, $"Column {i + 1}: '{dup}' appears more than once.", dup);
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
                        Add(i, ProblemKind.TooManyAnswers, $"Column {i + 1}: '{question.Text}' allows only one answer.");
                    }
                }
                else
                {
                    if (!question.AllowMultipleAnswers && selected.Count > 1)
                    {
                        Add(i, ProblemKind.TooManyAnswers, $"Column {i + 1}: '{question.Text}' allows only one answer, got {selected.Count}: {string.Join(", ", selected)}.");
                    }

                    foreach (string answer in unknown)
                    {
                        Add(i, ProblemKind.InvalidValue, $"Column {i + 1}: '{answer}' is not a valid answer for '{question.Text}'.", answer);
                    }
                }
            }

            Problems = problems;
        }

        // Replaces one value inside a cell ("ChatGPT;Bubbi;" -> "ChatGPT;Claude;").
        // An empty newValue removes it. Other values in the cell are kept.
        public bool ReplaceValue(int column, string oldValue, string newValue)
        {
            if (column < 0 || column >= Answers.Count)
                return false;

            string cell = Answers[column] ?? string.Empty;
            List<string> parts = SplitAnswers(cell);
            bool changed = false;
            var updated = new List<string>();

            foreach (string part in parts)
            {
                if (TextNormalizer.AreEqual(part, oldValue))
                {
                    changed = true;
                    if (!string.IsNullOrWhiteSpace(newValue))
                        updated.Add(newValue.Trim());
                }
                else
                {
                    updated.Add(part);
                }
            }

            if (!changed)
                return false;

            // Keep the dataset's format: multi-answer cells end with ';'
            string joined = string.Join(";", updated);
            if (updated.Count > 0 && cell.TrimEnd().EndsWith(';'))
                joined += ";";

            Answers[column] = joined;
            return true;
        }

        // False when every question is empty (only separators or spaces count as empty too)
        public bool HasAnyAnswer => Answers.Any(a => SplitAnswers(a).Count > 0);

        // How a cell is written to the cleaned file: empty pieces are dropped ("Ja;;Nej;" -> "Ja;Nej;"),
        // and a cell with no values at all (e.g. ";") becomes empty. Free text is only trimmed,
        // because it may contain ';' as normal punctuation.
        public static string CleanCell(string? cell, bool isFreeText)
        {
            string text = (cell ?? string.Empty).Trim();
            if (isFreeText)
                return text;

            var values = SplitAnswers(text);
            return JoinLikeOriginal(text, values);
        }

        // The separate values in one cell, e.g. ["Ja", "Nej"] for "Ja;Nej;"
        public List<string> GetValues(int column) =>
            column >= 0 && column < Answers.Count ? SplitAnswers(Answers[column]) : new List<string>();

        // Fills in an empty cell. Multi-answer cells end with ';' like the rest of the dataset
        public void SetAnswer(int column, string value, bool multipleAnswers)
        {
            if (column < 0 || column >= Answers.Count)
                return;

            value = value.Trim();
            Answers[column] = multipleAnswers && value.Length > 0 && !value.EndsWith(';') ? value + ";" : value;
        }

        // "Claude;claude;ChatGPT;" -> "Claude;ChatGPT;" (keeps the first spelling of each value)
        public bool RemoveDuplicateValues(int column)
        {
            var values = GetValues(column);
            var distinct = values.DistinctBy(TextNormalizer.Normalize).ToList();
            if (distinct.Count == values.Count)
                return false;

            Answers[column] = JoinLikeOriginal(Answers[column], distinct);
            return true;
        }

        // "Ja;Nej;" -> "Ja;" (keeps only the chosen value)
        public bool KeepOnlyValue(int column, string value)
        {
            var values = GetValues(column);
            var kept = values.Where(v => TextNormalizer.AreEqual(v, value)).Take(1).ToList();
            if (kept.Count == 0 || values.Count == 1)
                return false;

            Answers[column] = JoinLikeOriginal(Answers[column], kept);
            return true;
        }

        // Keeps the dataset's format: cells that ended with ';' still do
        public static string JoinLikeOriginal(string? originalCell, List<string> values)
        {
            string joined = string.Join(";", values);
            if (values.Count > 0 && (originalCell ?? string.Empty).TrimEnd().EndsWith(';'))
                joined += ";";
            return joined;
        }

        public static List<string> SplitAnswers(string? cell) =>
            (cell ?? string.Empty)
                .Split(Separators, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList();

        private static bool IsPossibleAnswer(AskedQuestion question, string answer) =>
            question.PossibleAnswers.Any(p => TextNormalizer.AreEqual(p.Text, answer));
    }
}