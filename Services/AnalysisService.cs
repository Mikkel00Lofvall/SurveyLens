using SurveyLens.Models;

namespace SurveyLens.Services
{
    // Looks for patterns across questions: comparisons between groups, questions that share an answer scale,
    // and respondent profiles. Driven by the configured questions only. Every count below the minimum number
    // of respondents is hidden, so the analysis shows patterns without pointing at individuals.
    public class AnalysisService
    {
        // Questions with defined answer options (free text can't be grouped)
        public static bool IsCategorical(AskedQuestion q) => q.PossibleAnswers is { Count: > 0 };

        // One answer per respondent, so respondents split into separate groups
        public static bool IsSingleChoice(AskedQuestion q) => IsCategorical(q) && !q.AllowMultipleAnswers;

        // The answer options, plus one for anything else ("Other" or invalid answers)
        public static List<string> Categories(AskedQuestion q) =>
            q.PossibleAnswers.Select(a => a.Text).Append(q.AllowOtherAnswer ? "Other" : "Invalid answers").ToList();

        // The options a respondent chose (option indexes; anything unknown is the last index)
        public static HashSet<int> Chosen(QuestionaireEntry entry, int column, AskedQuestion q)
        {
            var result = new HashSet<int>();
            if (column >= entry.Answers.Count)
                return result;

            foreach (string part in QuestionaireEntry.SplitAnswers(entry.Answers[column]))
            {
                int index = q.PossibleAnswers.FindIndex(a => TextNormalizer.AreEqual(a.Text, part));
                result.Add(index >= 0 ? index : q.PossibleAnswers.Count);
            }
            return result;
        }

        // ---- Compare: the answers to one question, split by the answers to another
        public CrossTable Compare(List<AskedQuestion> questions, List<QuestionaireEntry> entries, int splitBy, int show, int minRespondents)
        {
            var splitQuestion = questions[splitBy];
            var groups = Categories(splitQuestion)
                .Select((label, index) => (Label: label, Detail: string.Empty,
                                           Members: entries.Where(e => Chosen(e, splitBy, splitQuestion).Contains(index)).ToList()))
                .ToList();

            var table = BuildTable(questions, groups, show, minRespondents);
            table.RowsOverlap = splitQuestion.AllowMultipleAnswers;
            return table;
        }

        // ---- Answer scales: questions with identical answer options, one row per question
        public List<ScaleGroup> ScaleGroups(List<AskedQuestion> questions, List<QuestionaireEntry> entries, int minRespondents)
        {
            return Enumerable.Range(0, questions.Count)
                .Where(i => IsSingleChoice(questions[i]) && questions[i].PossibleAnswers.Count >= 2)
                .GroupBy(i => string.Join("|", questions[i].PossibleAnswers.Select(a => TextNormalizer.Normalize(a.Text))))
                .Where(g => g.Count() >= 2)
                .Select(g => new ScaleGroup
                {
                    Questions = g.ToList(),
                    Table = BuildScaleTable(questions, entries, g.ToList(), minRespondents)
                })
                .ToList();
        }

        private static CrossTable BuildScaleTable(List<AskedQuestion> questions, List<QuestionaireEntry> entries, List<int> rows, int minRespondents)
        {
            var categories = Categories(questions[rows[0]]);
            var table = new CrossTable { MinRespondents = minRespondents };

            foreach (int column in rows)
            {
                var counts = new int[categories.Count];
                int answered = 0;
                foreach (var entry in entries)
                {
                    var chosen = Chosen(entry, column, questions[column]);
                    if (chosen.Count == 0) continue;
                    answered++;
                    foreach (int c in chosen) counts[c]++;
                }

                var row = MakeRow($"Q{column + 1}", questions[column].Text, counts, answered, minRespondents);
                if (row is null) table.HiddenRows++;
                else table.Rows.Add(row);
            }

            return Finish(table, categories, singleAnswer: true);
        }

        // Pools the answers to several questions with the same scale, e.g. all schoolwork scenarios against all exam scenarios.
        // Each row counts answers, not respondents: one respondent answering 3 questions adds 3 answers.
        public CrossTable PoolScale(List<AskedQuestion> questions, List<QuestionaireEntry> entries,
            List<(string Name, List<int> Questions)> sets, int minRespondents)
        {
            var nonEmpty = sets.Where(s => s.Questions.Count > 0).ToList();
            var categories = nonEmpty.Count > 0 ? Categories(questions[nonEmpty[0].Questions[0]]) : new List<string>();
            var table = new CrossTable { MinRespondents = minRespondents };

            foreach (var (name, columns) in nonEmpty)
            {
                var counts = new int[categories.Count];
                int answers = 0;
                foreach (var entry in entries)
                    foreach (int column in columns)
                        foreach (int c in Chosen(entry, column, questions[column]))
                        {
                            counts[c]++;
                            answers++;
                        }

                string detail = string.Join(", ", columns.Select(c => $"Q{c + 1}"));
                var row = MakeRow(name, detail, counts, answers, minRespondents);
                if (row is null) table.HiddenRows++;
                else table.Rows.Add(row);
            }

            return Finish(table, categories, singleAnswer: true);
        }

        // ---- Profiles: respondents grouped by their combination of answers to a few single-choice questions
        public ProfileResult Profiles(List<AskedQuestion> questions, List<QuestionaireEntry> entries, List<int> defining, int minRespondents)
        {
            var result = new ProfileResult { Questions = defining.ToList(), MinRespondents = minRespondents };
            if (defining.Count == 0)
                return result;

            var combinations = new Dictionary<string, (List<int> Answers, List<QuestionaireEntry> Members)>();
            foreach (var entry in entries)
            {
                var answers = new List<int>();
                foreach (int column in defining)
                {
                    var chosen = Chosen(entry, column, questions[column]);
                    if (chosen.Count != 1) break;
                    answers.Add(chosen.First());
                }

                if (answers.Count != defining.Count)
                {
                    result.NotClassified++;
                    continue;
                }

                result.Classified++;
                string key = string.Join(",", answers);
                if (!combinations.TryGetValue(key, out var group))
                    combinations[key] = group = (answers, new List<QuestionaireEntry>());
                group.Members.Add(entry);
            }

            var large = combinations.Values.Where(c => c.Members.Count >= minRespondents)
                .OrderByDescending(c => c.Members.Count).ThenBy(c => string.Join(",", c.Answers)).ToList();
            var small = combinations.Values.Where(c => c.Members.Count < minRespondents).ToList();

            for (int p = 0; p < large.Count; p++)
            {
                result.Profiles.Add(new RespondentProfile
                {
                    Name = $"Profile {(char)('A' + p % 26)}{(p >= 26 ? (p / 26).ToString() : "")}",
                    Answers = large[p].Answers.Select((a, i) => Categories(questions[defining[i]])[a]).ToList(),
                    Members = large[p].Members
                });
            }

            result.SmallCombinations = small.Count;
            result.SmallCombinationRespondents = small.Sum(c => c.Members.Count);

            // Together the small combinations may be big enough to show as one mixed group
            if (result.SmallCombinationRespondents >= minRespondents)
            {
                result.Profiles.Add(new RespondentProfile
                {
                    Name = "Other combinations",
                    IsCombinedSmallGroups = true,
                    Members = small.SelectMany(c => c.Members).ToList()
                });
            }

            return result;
        }

        // The answers to one question for each profile
        public CrossTable CompareProfiles(List<AskedQuestion> questions, ProfileResult profiles, int show, int minRespondents) =>
            BuildTable(questions, profiles.Profiles.Select(p => (p.Name, string.Join(" · ", p.Answers), p.Members)).ToList(), show, minRespondents);

        // ---- Shared table building
        private static CrossTable BuildTable(List<AskedQuestion> questions, List<(string Label, string Detail, List<QuestionaireEntry> Members)> groups,
            int show, int minRespondents)
        {
            var showQuestion = questions[show];
            var categories = Categories(showQuestion);
            var table = new CrossTable { MinRespondents = minRespondents, MultipleAnswers = showQuestion.AllowMultipleAnswers };

            foreach (var (label, detail, members) in groups)
            {
                var counts = new int[categories.Count];
                int answered = 0;
                foreach (var entry in members)
                {
                    var chosen = Chosen(entry, show, showQuestion);
                    if (chosen.Count == 0) continue;
                    answered++;
                    foreach (int c in chosen) counts[c]++;
                }

                if (answered == 0)
                    continue;

                var row = MakeRow(label, detail, counts, answered, minRespondents);
                if (row is null) table.HiddenRows++;
                else table.Rows.Add(row);
            }

            return Finish(table, categories, singleAnswer: !showQuestion.AllowMultipleAnswers);
        }

        // One row, or null when the group is too small to show at all
        private static CrossTableRow? MakeRow(string label, string detail, int[] counts, int total, int minRespondents)
        {
            if (total < minRespondents)
                return null;

            var row = new CrossTableRow { Label = label, Detail = detail, Respondents = total };
            foreach (int count in counts)
            {
                row.Cells.Add(new CrossTableCell
                {
                    Count = count,
                    Percent = total == 0 ? 0 : 100.0 * count / total,
                    Suppressed = count > 0 && count < minRespondents
                });
            }

            return row;
        }

        // Drops the "Other" column when nobody is in it, then makes sure no hidden count can be worked out
        private static CrossTable Finish(CrossTable table, List<string> categories, bool singleAnswer)
        {
            table.Categories = categories;
            int last = categories.Count - 1;
            if (last >= 0 && table.Rows.All(r => r.Cells[last].Count == 0))
            {
                table.Categories.RemoveAt(last);
                foreach (var row in table.Rows)
                    row.Cells.RemoveAt(last);
            }

            // When each respondent gives one answer, a row adds up to its total: a single hidden cell could be
            // worked out from the others, so the next smallest cell is hidden too
            if (singleAnswer)
            {
                foreach (var row in table.Rows.Where(r => r.Cells.Count(c => c.Suppressed) == 1))
                {
                    var next = row.Cells.Where(c => !c.Suppressed).OrderBy(c => c.Count).FirstOrDefault();
                    if (next is not null)
                        next.Suppressed = true;
                }
            }

            return table;
        }
    }
}
