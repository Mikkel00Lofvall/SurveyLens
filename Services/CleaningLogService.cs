using System.Text;
using System.Text.Json;
using SurveyLens.Enums;
using SurveyLens.Models;

namespace SurveyLens.Services
{
    // Builds a log for each saved cleaned file and keeps it in the Logs folder
    public class CleaningLogService
    {
        private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

        private readonly FileService _fileService;
        private readonly ExcelReaderService _reader;

        public CleaningLogService(FileService fileService, ExcelReaderService reader)
        {
            _fileService = fileService;
            _reader = reader;
        }

        public CleaningLog Build(string rawFilePath, CleanedFileResult cleaned, List<AskedQuestion> questions,
            List<QuestionaireEntry> entries, FinalDataResult final, CleaningSettings settings,
            IEnumerable<string> steps, int problemsAllowed, int responsesExcluded)
        {
            return new CleaningLog
            {
                CreatedAt = DateTime.Now,
                RawFileName = Path.GetFileName(rawFilePath),
                CleanedFileName = Path.GetFileName(cleaned.FilePath),
                Settings = new CleaningSettings
                {
                    MinAnsweredQuestions = settings.MinAnsweredQuestions,
                    MinRespondentsPerAnswer = settings.MinRespondentsPerAnswer,
                    RemoveDateColumns = settings.RemoveDateColumns,
                    RemovePersonalColumns = settings.RemovePersonalColumns,
                    ShuffleResponses = settings.ShuffleResponses
                },
                Steps = steps.ToList(),
                RemovedColumns = cleaned.RemovedColumns,
                Quality = BuildQuality(rawFilePath, questions, entries, final, problemsAllowed, responsesExcluded)
            };
        }

        // Compares the data as uploaded (read again from the raw file) with the final data
        private DataQualityReport BuildQuality(string rawFilePath, List<AskedQuestion> questions,
            List<QuestionaireEntry> entries, FinalDataResult final, int problemsAllowed, int responsesExcluded)
        {
            var raw = _reader.Read(rawFilePath, questions).Entries;
            foreach (var entry in raw)
                entry.Validate(questions);

            var freeText = questions.Select(q => !FinalDataBuilder.SplitsValues(q)).ToList();
            string RawCell(QuestionaireEntry e, int i) => QuestionaireEntry.CleanCell(i < e.Answers.Count ? e.Answers[i] : string.Empty, freeText[i]);

            var report = new DataQualityReport
            {
                QuestionCount = questions.Count,
                ResponsesReceived = raw.Count,
                ResponsesKept = final.KeptCount,
                ResponsesExcluded = responsesExcluded,
                ResponsesEmpty = final.EmptyResponses.Count,
                ResponsesTooFewAnswers = final.TooFewAnswers.Count,
                CellsTotal = raw.Count * questions.Count,
                ProblemsAllowed = problemsAllowed,
                AnswersHidden = final.HiddenAnswers.Sum(h => h.Count),
                ProblemsAtUpload = raw.SelectMany(e => e.Problems)
                    .GroupBy(p => p.Kind)
                    .OrderBy(g => g.Key)
                    .ToDictionary(g => g.Key.ToString(), g => g.Count())
            };

            // Final answers by the row they came from in the raw file
            var finalByRow = entries
                .Where(e => final.Answers.ContainsKey(e.Id))
                .ToDictionary(e => e.SourceRow, e => final.Answers[e.Id]);

            for (int i = 0; i < questions.Count; i++)
            {
                var quality = new QuestionQuality { Number = i + 1, Text = questions[i].Text };

                foreach (var entry in raw)
                {
                    string cell = RawCell(entry, i);
                    if (cell.Length > 0)
                    {
                        quality.AnsweredAtUpload++;
                        // An empty cell is missing, not inaccurate, so it only counts against completeness
                        if (entry.Problems.Any(p => p.Column == i && p.Kind is not (ProblemKind.NoAnswer or ProblemKind.OutOfScope)))
                            quality.InvalidAtUpload++;
                    }

                    if (finalByRow.TryGetValue(entry.SourceRow, out var finalCells))
                    {
                        if (finalCells[i].Length > 0)
                            quality.AnsweredInCleaned++;
                        if (!string.Equals(cell, finalCells[i], StringComparison.Ordinal))
                            quality.Changed++;
                    }
                }

                quality.HiddenAnswers = final.HiddenAnswers.Where(h => h.Column == i).Sum(h => h.Count);
                report.Questions.Add(quality);
            }

            report.CellsAnswered = report.Questions.Sum(q => q.AnsweredAtUpload);
            report.CellsInvalid = report.Questions.Sum(q => q.InvalidAtUpload);
            report.CellsChanged = report.Questions.Sum(q => q.Changed);
            report.CellsInKeptResponses = finalByRow.Count * questions.Count;
            return report;
        }

        // Saved as "<cleaned file name>_log.json" in the Logs folder
        public async Task<string> SaveAsync(CleaningLog log)
        {
            string name = Path.GetFileNameWithoutExtension(log.CleanedFileName);
            byte[] json = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(log, JsonOptions));
            return await _fileService.SaveAsync(json, $"{name}_log.json", DataDirectory.Logs);
        }

        public List<FileInfo> List() => _fileService.ListFiles(DataDirectory.Logs, "*.json");

        public CleaningLog? Load(string path) =>
            JsonSerializer.Deserialize<CleaningLog>(File.ReadAllText(path), JsonOptions);
    }
}
