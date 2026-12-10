using SurveyLens.Models;

namespace SurveyLens.Services
{
    // Turns survey entries into one bar chart per question.
    // Everything is driven by the configured questions, nothing is specific to one survey.
    public class ChartDataService
    {
        // Free-text questions show the most common answers; the rest are folded into one bar
        private const int MaxFreeTextBars = 10;

        // minRespondents: answers chosen by fewer respondents are not shown, so nobody can be recognised by a rare answer
        public List<QuestionChart> BuildCharts(List<AskedQuestion> questions, List<QuestionaireEntry> entries, int minRespondents = 1)
        {
            var charts = new List<QuestionChart>();
            for (int i = 0; i < questions.Count; i++)
                charts.Add(BuildChart(i, questions[i], entries, Math.Max(1, minRespondents)));
            return charts;
        }

        private static QuestionChart BuildChart(int column, AskedQuestion question, List<QuestionaireEntry> entries, int minRespondents)
        {
            bool isFreeText = question.PossibleAnswers == null || question.PossibleAnswers.Count == 0;

            var chart = new QuestionChart
            {
                Number = column + 1,
                QuestionText = question.Text,
                AllowMultipleAnswers = question.AllowMultipleAnswers,
                IsFreeText = isFreeText
            };

            // Each respondent's answers to this question, one list per respondent
            var answersPerRespondent = entries
                .Select(e => column < e.Answers.Count ? GetParts(e.Answers[column], isFreeText, question.AllowMultipleAnswers) : new List<string>())
                .Where(parts => parts.Count > 0)
                .ToList();

            chart.AnsweredCount = answersPerRespondent.Count;

            chart.Bars = isFreeText
                ? BuildFreeTextBars(answersPerRespondent)
                : BuildOptionBars(question, answersPerRespondent, chart.OtherTexts);

            foreach (var bar in chart.Bars)
                bar.Percent = chart.AnsweredCount == 0 ? 0 : 100.0 * bar.Count / chart.AnsweredCount;

            if (minRespondents > 1)
            {
                chart.MinRespondents = minRespondents;
                chart.HiddenBarCount = chart.Bars.RemoveAll(b => b.Count < minRespondents);

                // The texts behind "Other" are only listed while that bar is shown
                if (!chart.Bars.Any(b => b.IsGroup))
                    chart.OtherTexts.Clear();
            }

            return chart;
        }

        private static List<string> GetParts(string? cell, bool isFreeText, bool allowMultiple)
        {
            // Free text may itself contain ';', so only split it when the question allows several answers
            if (isFreeText && !allowMultiple)
            {
                string text = (cell ?? string.Empty).Trim();
                return text.Length == 0 ? new List<string>() : new List<string> { text };
            }

            return QuestionaireEntry.SplitAnswers(cell);
        }

        // Questions with predefined answers: one bar per answer, in the order they were defined
        private static List<ChartBar> BuildOptionBars(AskedQuestion question, List<List<string>> answersPerRespondent, List<string> otherTexts)
        {
            var bars = question.PossibleAnswers
                .Select(a => new ChartBar { Label = a.Text })
                .ToList();

            int otherCount = 0;

            foreach (var parts in answersPerRespondent)
            {
                // Count each answer at most once per respondent
                var matched = new HashSet<int>();
                var unmatched = new List<string>();

                foreach (string part in parts)
                {
                    int index = question.PossibleAnswers.FindIndex(a => TextNormalizer.AreEqual(a.Text, part));
                    if (index >= 0) matched.Add(index);
                    else unmatched.Add(part);
                }

                foreach (int index in matched)
                    bars[index].Count++;

                if (unmatched.Count > 0)
                {
                    otherCount++;
                    otherTexts.Add(string.Join(";", unmatched));
                }
            }

            if (otherCount > 0)
            {
                bars.Add(new ChartBar
                {
                    Label = question.AllowOtherAnswer ? "Other" : "Invalid answers",
                    Count = otherCount,
                    IsGroup = true
                });
            }

            return bars;
        }

        // Free-text questions: group identical answers (ignoring case and spacing), most common first
        private static List<ChartBar> BuildFreeTextBars(List<List<string>> answersPerRespondent)
        {
            var groups = answersPerRespondent
                .SelectMany(parts => parts.DistinctBy(TextNormalizer.Normalize))
                .GroupBy(TextNormalizer.Normalize)
                .Select(g => new ChartBar { Label = g.First(), Count = g.Count() })
                .OrderByDescending(b => b.Count)
                .ThenBy(b => b.Label)
                .ToList();

            if (groups.Count <= MaxFreeTextBars)
                return groups;

            var top = groups.Take(MaxFreeTextBars - 1).ToList();
            var rest = groups.Skip(MaxFreeTextBars - 1).ToList();

            top.Add(new ChartBar
            {
                Label = $"All others ({rest.Count} different)",
                // Respondents, not answers, so a respondent with several rare answers counts once
                Count = answersPerRespondent.Count(parts =>
                    parts.Any(p => rest.Any(r => TextNormalizer.AreEqual(r.Label, p)))),
                IsGroup = true
            });

            return top;
        }
    }
}
