using System.Text.RegularExpressions;
using SurveyLens.Models;
using ClosedXML.Excel;

namespace SurveyLens.Services
{
    public class ExcelReaderService
    {
        public ExcelReadResult Read(string filePath, List<AskedQuestion> questions)
        {
            using var stream = File.Open(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            return Read(stream, questions);
        }

        // Reads one column per question, starting at the column whose header matches the first question
        public ExcelReadResult Read(Stream stream, List<AskedQuestion> questions)
        {
            if (questions.Count == 0)
                throw new InvalidOperationException("There are no questions to read.");

            using var workbook = new XLWorkbook(stream);
            var sheet = workbook.Worksheet(1);
            var headerRow = sheet.Row(1);

            // Only the header row decides which columns exist, so a stray cell further right doesn't add a column
            int lastHeaderColumn = headerRow.LastCellUsed()?.Address.ColumnNumber ?? 0;
            int firstQuestionColumn = FindFirstQuestionColumn(headerRow, lastHeaderColumn, questions[0].Text);

            int questionCount = questions.Count;
            int lastQuestionColumn = firstQuestionColumn + questionCount - 1;

            var result = new ExcelReadResult
            {
                MissingColumns = Math.Max(0, lastQuestionColumn - lastHeaderColumn)
            };

            for (int col = firstQuestionColumn; col <= lastQuestionColumn; col++)
                result.Headers.Add(headerRow.Cell(col).GetString().Trim());

            for (int col = lastQuestionColumn + 1; col <= lastHeaderColumn; col++)
                result.ExtraHeaders.Add(headerRow.Cell(col).GetString().Trim());

            int lastRow = sheet.LastRowUsed()?.RowNumber() ?? 0;
            for (int row = 2; row <= lastRow; row++)
            {
                var excelRow = sheet.Row(row);
                if (excelRow.IsEmpty())
                    continue;

                var entry = new QuestionaireEntry { SourceRow = row };
                for (int col = firstQuestionColumn; col <= lastQuestionColumn; col++)
                    entry.Answers.Add(excelRow.Cell(col).GetString().Trim());

                result.Entries.Add(entry);
            }

            return result;
        }

        // Reads the first sheet as a plain table (all columns, as shown in Excel), for inspecting a file
        public SheetPreview ReadPreview(string filePath, int maxRows)
        {
            using var stream = File.Open(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var workbook = new XLWorkbook(stream);
            var sheet = workbook.Worksheet(1);

            var headerRow = sheet.Row(1);
            int lastColumn = Math.Max(headerRow.LastCellUsed()?.Address.ColumnNumber ?? 0, sheet.LastColumnUsed()?.ColumnNumber() ?? 0);
            int lastRow = sheet.LastRowUsed()?.RowNumber() ?? 0;

            var preview = new SheetPreview
            {
                SheetName = sheet.Name,
                TotalRows = Math.Max(0, lastRow - 1)
            };

            for (int col = 1; col <= lastColumn; col++)
                preview.Headers.Add(headerRow.Cell(col).GetFormattedString());

            for (int row = 2; row <= lastRow && preview.Rows.Count < maxRows; row++)
            {
                var excelRow = sheet.Row(row);
                preview.Rows.Add(Enumerable.Range(1, lastColumn).Select(col => excelRow.Cell(col).GetFormattedString()).ToList());
            }

            return preview;
        }

        // The date/time columns outside the question columns (e.g. when a response was started or finished),
        // as (column number, header). Found by their contents, not their names, so it works for any survey.
        public List<(int Column, string Header)> FindDateColumns(string filePath, List<AskedQuestion> questions)
        {
            using var stream = File.Open(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var workbook = new XLWorkbook(stream);
            var sheet = workbook.Worksheet(1);
            var headerRow = sheet.Row(1);
            int lastHeaderColumn = headerRow.LastCellUsed()?.Address.ColumnNumber ?? 0;
            int firstQuestionColumn = FindFirstQuestionColumn(headerRow, lastHeaderColumn, questions[0].Text);
            return FindDateColumns(sheet, firstQuestionColumn, questions.Count);
        }

        // Dates written as text, e.g. "2026-12-09 10:51" or "9/12/26"
        private static readonly Regex DateText = new(@"^\d{1,4}[-/.]\d{1,2}[-/.]\d{1,4}", RegexOptions.Compiled);

        // Excel number formats that show a date or time (contain d/m/y or h:mm), ignoring quoted text
        private static readonly Regex DateFormat = new(@"(^|[^""\\])([dy]{1,4}|m{1,4}[^""]*[dy]|h{1,2}:mm)", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        public static List<(int Column, string Header)> FindDateColumns(IXLWorksheet sheet, int firstQuestionColumn, int questionCount)
        {
            var headerRow = sheet.Row(1);
            int lastColumn = Math.Max(headerRow.LastCellUsed()?.Address.ColumnNumber ?? 0, sheet.LastColumnUsed()?.ColumnNumber() ?? 0);
            int lastRow = sheet.LastRowUsed()?.RowNumber() ?? 0;
            int lastQuestionColumn = firstQuestionColumn + questionCount - 1;

            var result = new List<(int, string)>();
            for (int col = 1; col <= lastColumn; col++)
            {
                if (col >= firstQuestionColumn && col <= lastQuestionColumn)
                    continue;

                int filled = 0, dates = 0;
                bool hasDateFormat = false;
                for (int row = 2; row <= lastRow; row++)
                {
                    var cell = sheet.Cell(row, col);
                    hasDateFormat |= IsDateFormat(cell);
                    if (cell.IsEmpty())
                        continue;

                    filled++;
                    if (cell.DataType is XLDataType.DateTime or XLDataType.TimeSpan || DateText.IsMatch(cell.GetString().Trim()))
                        dates++;
                }

                // Mostly dates, or an empty column formatted for dates
                if ((filled > 0 && dates * 2 >= filled) || (filled == 0 && hasDateFormat))
                    result.Add((col, headerRow.Cell(col).GetString().Trim()));
            }

            return result;
        }

        private static bool IsDateFormat(IXLCell cell)
        {
            var format = cell.Style.NumberFormat;
            // Excel's built-in date and time formats
            if (format.NumberFormatId is >= 14 and <= 22 or >= 45 and <= 47)
                return true;
            return !string.IsNullOrEmpty(format.Format) && DateFormat.IsMatch(format.Format);
        }

        public static int FindFirstQuestionColumn(IXLRow headerRow, int lastColumn, string firstQuestionText)
        {
            for (int col = 1; col <= lastColumn; col++)
            {
                if (TextNormalizer.AreEqual(headerRow.Cell(col).GetString(), firstQuestionText))
                    return col;
            }

            throw new InvalidOperationException(
                $"Could not find a column called \"{firstQuestionText}\" in row 1 of the first sheet. " +
                "Check that the first question's text matches the Excel column header.");
        }
    }
}
