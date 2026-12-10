using SurveyLens.Models;

namespace SurveyLens.Services
{
    // Works out the final cleaned dataset from the cleaned responses and the cleaning settings.
    // Empty answers, responses with too few answers and rare answers never make it into the result.
    public class FinalDataBuilder
    {
        public FinalDataResult Build(List<AskedQuestion> questions, List<QuestionaireEntry> entries,
            ISet<Guid> excludedEntries, CleaningSettings settings)
        {
            var result = new FinalDataResult();

            // Free text is one value per cell; everything else can hold several values separated by ';'
            var splits = questions.Select(SplitsValues).ToList();

            var cells = entries
                .Where(e => !excludedEntries.Contains(e.Id))
                .ToDictionary(
                    e => e.Id,
                    e => questions.Select((q, i) => QuestionaireEntry.CleanCell(i < e.Answers.Count ? e.Answers[i] : string.Empty, !splits[i])).ToList());

            int minAnswered = Math.Max(1, settings.MinAnsweredQuestions);
            int minRespondents = Math.Max(1, settings.MinRespondentsPerAnswer);
            var alreadyHidden = new HashSet<string>();

            // Leaving out a response can make an answer rare, and hiding a rare answer can leave a response
            // with too few answers, so repeat until nothing changes
            bool changed = true;
            while (changed)
            {
                changed = false;

                foreach (var (id, row) in cells.ToList())
                {
                    int answered = row.Select((cell, i) => ValuesOf(cell, splits[i]).Count).Count(n => n > 0);
                    if (answered == 0)
                    {
                        result.EmptyResponses.Add(id);
                        cells.Remove(id);
                        changed = true;
                    }
                    else if (answered < minAnswered)
                    {
                        result.TooFewAnswers.Add(id);
                        cells.Remove(id);
                        changed = true;
                    }
                }

                if (minRespondents <= 1)
                    continue;

                for (int col = 0; col < questions.Count; col++)
                {
                    int column = col;

                    // How many respondents gave each answer (a respondent counts once per answer)
                    var counts = cells.Values
                        .SelectMany(row => ValuesOf(row[column], splits[column]).DistinctBy(TextNormalizer.Normalize))
                        .GroupBy(TextNormalizer.Normalize)
                        .ToDictionary(g => g.Key, g => (Count: g.Count(), Spelling: g.First()));

                    var rare = counts.Where(c => c.Value.Count < minRespondents).Select(c => c.Key).ToHashSet();
                    if (rare.Count == 0)
                        continue;

                    foreach (string key in rare)
                    {
                        if (alreadyHidden.Add($"{column}|{key}"))
                            result.HiddenAnswers.Add(new HiddenAnswer { Column = column, Value = counts[key].Spelling, Count = counts[key].Count });
                    }

                    foreach (var row in cells.Values)
                    {
                        var values = ValuesOf(row[column], splits[column]);
                        var kept = values.Where(v => !rare.Contains(TextNormalizer.Normalize(v))).ToList();
                        if (kept.Count != values.Count)
                            row[column] = splits[column] ? QuestionaireEntry.JoinLikeOriginal(row[column], kept) : string.Empty;
                    }

                    changed = true;
                }
            }

            foreach (var (id, row) in cells)
                result.Answers[id] = row;

            result.HiddenAnswers.Sort((a, b) => a.Column != b.Column ? a.Column.CompareTo(b.Column) : string.Compare(a.Value, b.Value, StringComparison.CurrentCulture));
            return result;
        }

        // Free-text questions keep the whole cell as one answer, since ';' can be normal punctuation there
        public static bool SplitsValues(AskedQuestion question) =>
            (question.PossibleAnswers != null && question.PossibleAnswers.Count > 0) || question.AllowMultipleAnswers;

        private static List<string> ValuesOf(string cell, bool split) =>
            split ? QuestionaireEntry.SplitAnswers(cell)
                  : (string.IsNullOrWhiteSpace(cell) ? new List<string>() : new List<string> { cell.Trim() });
    }
}
