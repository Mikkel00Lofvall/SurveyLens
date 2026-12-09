using SurveyLens.Models;
using ClosedXML.Excel;

namespace SurveyLens.Services
{
    public class ExcelReaderService
    {

        public (List<string> Headers, List<QuestionaireEntry> Entries) Read(string filePath, string FirstQuestionHeader)
        {
            using var stream = File.Open(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            return Read(stream, FirstQuestionHeader);
        }

        public (List<string> Headers, List<QuestionaireEntry> Entries) Read(Stream stream, string FirstQuestionHeader)
        {
            using var workbook = new XLWorkbook(stream);
            var sheet = workbook.Worksheet(1);

            var headerRow = sheet.Row(1);
            int lastColumn = sheet.LastColumnUsed()?.ColumnNumber() ?? 0;
            int lastRow = sheet.LastRowUsed()?.RowNumber() ?? 0;

            // Find the first question column
            int firstQuestionColumn = -1;
            for (int col = 1; col <= lastColumn; col++)
            {
                string header = headerRow.Cell(col).GetString().Trim();
                if (TextNormalizer.AreEqual(headerRow.Cell(col).GetString(), FirstQuestionHeader))
                {
                    firstQuestionColumn = col;
                    break;
                }
            }

            if (firstQuestionColumn == -1)
                throw new InvalidOperationException(
                    $"Could not find the column '{FirstQuestionHeader}' in the header row.");

            // Headers: from the first question to the end
            var headers = new List<string>();
            for (int col = firstQuestionColumn; col <= lastColumn; col++)
                headers.Add(headerRow.Cell(col).GetString().Trim());

            // Rows: only the question columns
            var entries = new List<QuestionaireEntry>();
            for (int row = 2; row <= lastRow; row++)
            {
                var excelRow = sheet.Row(row);
                if (excelRow.IsEmpty())
                    continue;

                var entry = new QuestionaireEntry();
                for (int col = firstQuestionColumn; col <= lastColumn; col++)
                    entry.Answers.Add(excelRow.Cell(col).GetString().Trim());

                entries.Add(entry);
            }

            return (headers, entries);
        }
        
    }
}

