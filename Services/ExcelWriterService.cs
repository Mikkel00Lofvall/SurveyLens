using ClosedXML.Excel;
using SurveyLens.Enums;
using SurveyLens.Models;

namespace SurveyLens.Services
{
    public class ExcelWriterService
    {
        private readonly FileService _fileService;

        public ExcelWriterService(FileService fileService)
        {
            _fileService = fileService;
        }

        // Writes the final dataset (see FinalDataBuilder) as a copy of the raw file in the Cleaned directory.
        // Responses that are not kept are deleted, and empty answers are blank cells.
        // The raw file is only opened for reading and is never modified.
        public async Task<CleanedFileResult> SaveCleanedCopyAsync(string rawFilePath, List<AskedQuestion> questions,
            List<QuestionaireEntry> entries, FinalDataResult finalData, CleaningSettings settings)
        {
            using var output = new MemoryStream();
            var removed = new List<SensitiveColumn>();

            using (var input = File.Open(rawFilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var workbook = new XLWorkbook(input))
            {
                var sheet = workbook.Worksheet(1);
                var headerRow = sheet.Row(1);
                int lastColumn = headerRow.LastCellUsed()?.Address.ColumnNumber ?? 0;
                int firstQuestionColumn = ExcelReaderService.FindFirstQuestionColumn(headerRow, lastColumn, questions[0].Text);

                var rowsToDelete = new List<int>();

                foreach (var entry in entries)
                {
                    if (entry.SourceRow < 2)
                        continue;

                    if (!finalData.Answers.TryGetValue(entry.Id, out var finalCells))
                    {
                        rowsToDelete.Add(entry.SourceRow);
                        continue;
                    }

                    for (int i = 0; i < finalCells.Count; i++)
                    {
                        string answer = finalCells[i];
                        var cell = sheet.Cell(entry.SourceRow, firstQuestionColumn + i);

                        // An empty answer is always a blank cell, never an empty text or a lone ';'
                        if (answer.Length == 0)
                        {
                            if (!cell.IsEmpty())
                                cell.Clear(XLClearOptions.Contents);
                            continue;
                        }

                        // Only touch cells that changed, so untouched cells keep their type and formatting
                        if (cell.GetString().Trim() != answer)
                            cell.Value = answer;
                    }
                }

                // Delete from the bottom up, so the row numbers above stay correct
                foreach (int row in rowsToDelete.OrderByDescending(r => r))
                    sheet.Row(row).Delete();

                var sensitive = ExcelReaderService.FindSensitiveColumns(sheet, firstQuestionColumn, questions.Count);

                // Rows are in the order people answered: shuffle them and number them again
                if (settings.ShuffleResponses)
                    ShuffleRows(sheet, sensitive.Where(c => c.Kind == SensitiveColumnKind.Identifier).Select(c => c.Column).ToList());

                // Dates/times (who answered when) and names/emails (who answered) are taken out, right to left
                removed = sensitive
                    .Where(c => c.Kind switch
                    {
                        SensitiveColumnKind.DateTime => settings.RemoveDateColumns,
                        SensitiveColumnKind.Personal => settings.RemovePersonalColumns,
                        _ => false
                    })
                    .ToList();
                foreach (var column in removed.OrderByDescending(c => c.Column))
                    sheet.Column(column.Column).Delete();

                workbook.SaveAs(output);
            }

            string name = Path.GetFileNameWithoutExtension(rawFilePath);
            string fileName = $"{name}_cleaned_{DateTime.Now:yyyyMMdd-HHmmss}.xlsx";

            return new CleanedFileResult
            {
                FilePath = await _fileService.SaveAsync(output, fileName, DataDirectory.Cleaned),
                RemovedColumns = removed
            };
        }

        // Puts the data rows (2..last) in random order by moving their values, then numbers the id columns 1..n
        private static void ShuffleRows(IXLWorksheet sheet, List<int> idColumns)
        {
            int lastRow = sheet.LastRowUsed()?.RowNumber() ?? 0;
            int lastColumn = sheet.LastColumnUsed()?.ColumnNumber() ?? 0;
            int count = lastRow - 1;
            if (count < 2)
                return;

            var rows = Enumerable.Range(2, count)
                .Select(r => Enumerable.Range(1, lastColumn).Select(c => sheet.Cell(r, c).Value).ToArray())
                .ToArray();
            Random.Shared.Shuffle(rows);

            for (int i = 0; i < count; i++)
            {
                for (int c = 1; c <= lastColumn; c++)
                    sheet.Cell(i + 2, c).Value = rows[i][c - 1];

                foreach (int column in idColumns)
                    sheet.Cell(i + 2, column).Value = i + 1;
            }
        }
    }
}
