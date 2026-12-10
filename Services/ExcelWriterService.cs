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
        public async Task<string> SaveCleanedCopyAsync(string rawFilePath, List<AskedQuestion> questions,
            List<QuestionaireEntry> entries, FinalDataResult finalData, bool removeDateColumns)
        {
            using var output = new MemoryStream();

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

                // Dates and times could show who answered when, so those columns are taken out (right to left)
                if (removeDateColumns)
                {
                    var dateColumns = ExcelReaderService.FindDateColumns(sheet, firstQuestionColumn, questions.Count);
                    foreach (var (column, _) in dateColumns.OrderByDescending(c => c.Column))
                        sheet.Column(column).Delete();
                }

                workbook.SaveAs(output);
            }

            string name = Path.GetFileNameWithoutExtension(rawFilePath);
            string fileName = $"{name}_cleaned_{DateTime.Now:yyyyMMdd-HHmmss}.xlsx";

            return await _fileService.SaveAsync(output, fileName, DataDirectory.Cleaned);
        }
    }
}
