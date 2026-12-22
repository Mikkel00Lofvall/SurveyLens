using System.Globalization;
using System.Security;
using System.Text;
using ClosedXML.Excel;
using SurveyLens.Models;

namespace SurveyLens.Services
{
    // Turns the charts and analysis tables into files for a report: a picture (SVG, made into a PNG by the page)
    // and an Excel file with the numbers. Pictures always use the light theme, so they work on white paper.
    // Hidden counts (fewer than the minimum respondents) stay hidden in every file.
    public class ChartExportService
    {
        private const string Font = "Segoe UI, system-ui, Arial, sans-serif";
        private const string Ink = "#0f172a", Muted = "#64748b", Grid = "#e2e8f0", Axis = "#cbd5e1", Bar = "#257de0", Hidden = "#f1f5f9";

        private static string F(double v) => v.ToString("0.##", CultureInfo.InvariantCulture);
        private static string Esc(string s) => SecurityElement.Escape(s) ?? string.Empty;

        // ---------- Pictures ----------

        // A bar chart for one question, like the one on the Charts page
        public SvgImage BarChart(QuestionChart chart)
        {
            const int width = 920, left = 24, labelWidth = 300, plotX = left + labelWidth + 16, plotWidth = 520, rowHeight = 34;
            var sb = new StringBuilder();
            double y = 30;

            foreach (string line in Wrap($"Q{chart.Number}. {chart.QuestionText}", 85, 3))
            {
                sb.Append($"<text x=\"{left}\" y=\"{F(y)}\" font-size=\"17\" font-weight=\"600\" fill=\"{Ink}\">{Esc(line)}</text>");
                y += 23;
            }

            string subtitle = $"{chart.AnsweredCount} answer{(chart.AnsweredCount == 1 ? "" : "s")}"
                + (chart.IsFreeText ? " · Free text, most common answers" : "")
                + (chart.AllowMultipleAnswers ? " · Multiple answers allowed, so percentages don't add up to 100%" : "");
            sb.Append($"<text x=\"{left}\" y=\"{F(y - 2)}\" font-size=\"13\" fill=\"{Muted}\">{Esc(subtitle)}</text>");
            y += 22;

            if (chart.AnsweredCount == 0 || !chart.Bars.Any())
            {
                string message = chart.AnsweredCount == 0
                    ? "Nobody answered this question."
                    : $"Every answer was chosen by fewer than {chart.MinRespondents} respondents, so they are all hidden.";
                sb.Append($"<text x=\"{left}\" y=\"{F(y + 10)}\" font-size=\"14\" fill=\"{Muted}\">{Esc(message)}</text>");
                y += 40;
            }
            else
            {
                double top = y, bottom = top + chart.Bars.Count * rowHeight;

                foreach (int tick in new[] { 0, 25, 50, 75, 100 })
                {
                    double x = plotX + plotWidth * tick / 100.0;
                    sb.Append($"<line x1=\"{F(x)}\" y1=\"{F(top)}\" x2=\"{F(x)}\" y2=\"{F(bottom)}\" stroke=\"{(tick == 0 ? Axis : Grid)}\"/>");
                    sb.Append($"<text x=\"{F(x)}\" y=\"{F(bottom + 18)}\" font-size=\"12\" text-anchor=\"middle\" fill=\"{Muted}\">{tick}%</text>");
                }

                for (int i = 0; i < chart.Bars.Count; i++)
                {
                    var bar = chart.Bars[i];
                    double rowTop = top + i * rowHeight, mid = rowTop + rowHeight / 2.0;

                    // Answer text, right-aligned against the plot (two lines at most)
                    var lines = Wrap(bar.Label, 38, 2);
                    double textY = mid + 4 - (lines.Count - 1) * 7;
                    foreach (string line in lines)
                    {
                        sb.Append($"<text x=\"{plotX - 16}\" y=\"{F(textY)}\" font-size=\"13\" text-anchor=\"end\" fill=\"{Ink}\">{Esc(line)}</text>");
                        textY += 15;
                    }

                    double barWidth = plotWidth * bar.Percent / 100.0;
                    string value = $"{bar.Count}/{chart.AnsweredCount}";
                    if (bar.Percent >= 15)
                    {
                        sb.Append($"<rect x=\"{plotX}\" y=\"{F(mid - 10)}\" width=\"{F(barWidth)}\" height=\"20\" rx=\"3\" fill=\"{Bar}\"/>");
                        sb.Append($"<text x=\"{F(plotX + barWidth - 8)}\" y=\"{F(mid + 4)}\" font-size=\"12\" font-weight=\"600\" text-anchor=\"end\" fill=\"#ffffff\">{value}</text>");
                    }
                    else
                    {
                        if (bar.Count > 0)
                            sb.Append($"<rect x=\"{plotX}\" y=\"{F(mid - 10)}\" width=\"{F(barWidth)}\" height=\"20\" rx=\"3\" fill=\"{Bar}\"/>");
                        sb.Append($"<text x=\"{F(plotX + barWidth + 6)}\" y=\"{F(mid + 4)}\" font-size=\"12\" fill=\"{Ink}\">{value}</text>");
                    }
                }

                y = bottom + 34;
            }

            if (chart.HiddenBarCount > 0)
            {
                sb.Append($"<text x=\"{left}\" y=\"{F(y)}\" font-size=\"12\" fill=\"{Muted}\">{chart.HiddenBarCount} answer{(chart.HiddenBarCount == 1 ? "" : "s")} hidden (chosen by fewer than {chart.MinRespondents})</text>");
                y += 22;
            }

            return Wrapper(sb, width, (int)Math.Ceiling(y + 6));
        }

        // A heat table: groups (rows) by answers (columns), like the tables on the Analysis page
        public SvgImage Table(CrossTable table, string title, string subtitle, string rowHeader)
        {
            const int left = 24, labelWidth = 290, nWidth = 54, cellWidth = 92, cellHeight = 42, gap = 2;
            int categories = table.Categories.Count;
            int width = Math.Max(560, left * 2 + labelWidth + nWidth + categories * cellWidth);
            var sb = new StringBuilder();
            double y = 30;

            int titleChars = (width - 2 * left) / 9;
            foreach (string line in Wrap(title, titleChars, 3))
            {
                sb.Append($"<text x=\"{left}\" y=\"{F(y)}\" font-size=\"17\" font-weight=\"600\" fill=\"{Ink}\">{Esc(line)}</text>");
                y += 23;
            }
            if (!string.IsNullOrEmpty(subtitle))
            {
                foreach (string line in Wrap(subtitle, (width - 2 * left) / 7, 2))
                {
                    sb.Append($"<text x=\"{left}\" y=\"{F(y - 2)}\" font-size=\"13\" fill=\"{Muted}\">{Esc(line)}</text>");
                    y += 18;
                }
            }
            y += 10;

            // Header
            double firstCell = left + labelWidth + nWidth;
            sb.Append($"<text x=\"{left}\" y=\"{F(y + 40)}\" font-size=\"12\" fill=\"{Muted}\">{Esc(rowHeader)}</text>");
            sb.Append($"<text x=\"{firstCell - 6}\" y=\"{F(y + 40)}\" font-size=\"12\" text-anchor=\"end\" fill=\"{Muted}\">n</text>");
            for (int c = 0; c < categories; c++)
            {
                var lines = Wrap(table.Categories[c], 13, 3);
                double textY = y + 52 - lines.Count * 14;
                foreach (string line in lines)
                {
                    sb.Append($"<text x=\"{F(firstCell + c * cellWidth + cellWidth / 2.0)}\" y=\"{F(textY + 12)}\" font-size=\"12\" font-weight=\"600\" text-anchor=\"middle\" fill=\"{Ink}\">{Esc(line)}</text>");
                    textY += 14;
                }
            }
            y += 60;

            foreach (var row in table.Rows)
            {
                double mid = y + cellHeight / 2.0;
                var labelLines = Wrap(row.Label, 36, 2);
                bool hasDetail = !string.IsNullOrEmpty(row.Detail);
                int textLines = labelLines.Count + (hasDetail ? 1 : 0);
                double textY = mid + 4 - (textLines - 1) * 7;

                foreach (string line in labelLines)
                {
                    sb.Append($"<text x=\"{left}\" y=\"{F(textY)}\" font-size=\"13\" font-weight=\"600\" fill=\"{Ink}\">{Esc(line)}</text>");
                    textY += 14;
                }
                if (hasDetail)
                    sb.Append($"<text x=\"{left}\" y=\"{F(textY)}\" font-size=\"11\" fill=\"{Muted}\">{Esc(Wrap(row.Detail, 44, 1)[0])}</text>");

                sb.Append($"<text x=\"{firstCell - 6}\" y=\"{F(mid + 4)}\" font-size=\"12\" text-anchor=\"end\" fill=\"{Muted}\">{row.Respondents}</text>");

                for (int c = 0; c < row.Cells.Count; c++)
                {
                    var cell = row.Cells[c];
                    double x = firstCell + c * cellWidth + gap / 2.0;
                    double w = cellWidth - gap, h = cellHeight - gap;

                    if (cell.Suppressed)
                    {
                        sb.Append($"<rect x=\"{F(x)}\" y=\"{F(y + gap / 2.0)}\" width=\"{F(w)}\" height=\"{F(h)}\" rx=\"4\" fill=\"{Hidden}\"/>");
                        sb.Append($"<text x=\"{F(x + w / 2)}\" y=\"{F(mid + 4)}\" font-size=\"12\" text-anchor=\"middle\" fill=\"{Muted}\">&lt;{table.MinRespondents}</text>");
                    }
                    else
                    {
                        double alpha = 0.06 + 0.94 * cell.Percent / 100;
                        sb.Append($"<rect x=\"{F(x)}\" y=\"{F(y + gap / 2.0)}\" width=\"{F(w)}\" height=\"{F(h)}\" rx=\"4\" fill=\"{Blend(alpha)}\"/>");
                        sb.Append($"<text x=\"{F(x + w / 2)}\" y=\"{F(mid + 4)}\" font-size=\"13\" font-weight=\"600\" text-anchor=\"middle\" fill=\"{(alpha > 0.75 ? "#ffffff" : Ink)}\">{cell.Percent.ToString("0", CultureInfo.InvariantCulture)}%</text>");
                    }
                }
                y += cellHeight;
            }

            y += 18;
            foreach (string note in Notes(table))
            {
                foreach (string line in Wrap(note, (width - 2 * left) / 6, 2))
                {
                    sb.Append($"<text x=\"{left}\" y=\"{F(y)}\" font-size=\"11\" fill=\"{Muted}\">{Esc(line)}</text>");
                    y += 15;
                }
            }

            return Wrapper(sb, width, (int)Math.Ceiling(y + 8));
        }

        private static IEnumerable<string> Notes(CrossTable table)
        {
            yield return $"Share of each row's respondents who gave the answer. Darker blue = larger share. \"<{table.MinRespondents}\" = hidden, fewer than {table.MinRespondents} respondents.";
            if (table.MultipleAnswers)
                yield return "Several answers were allowed, so a row can add up to more than 100%.";
            if (table.RowsOverlap)
                yield return "A respondent can be in more than one row.";
            if (table.HiddenRows > 0)
                yield return $"{table.HiddenRows} group{(table.HiddenRows == 1 ? "" : "s")} with fewer than {table.MinRespondents} respondents not shown.";
        }

        // The heat colour (37,125,224) at a given opacity over a white page
        private static string Blend(double alpha)
        {
            int Mix(int colour) => (int)Math.Round(255 * (1 - alpha) + colour * alpha);
            return $"#{Mix(37):x2}{Mix(125):x2}{Mix(224):x2}";
        }

        private static SvgImage Wrapper(StringBuilder body, int width, int height) =>
            new($"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{width}\" height=\"{height}\" viewBox=\"0 0 {width} {height}\" font-family=\"{Font}\">" +
                $"<rect width=\"{width}\" height=\"{height}\" fill=\"#ffffff\"/>{body}</svg>", width, height);

        // Breaks text into lines of at most maxChars characters, with "…" if it needs more than maxLines
        private static List<string> Wrap(string text, int maxChars, int maxLines)
        {
            var lines = new List<string>();
            string current = string.Empty;

            foreach (string word in (text ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                string piece = word;
                while (piece.Length > maxChars)
                {
                    if (current.Length > 0) { lines.Add(current); current = string.Empty; }
                    lines.Add(piece[..maxChars]);
                    piece = piece[maxChars..];
                }

                if (current.Length == 0) current = piece;
                else if (current.Length + 1 + piece.Length <= maxChars) current += " " + piece;
                else { lines.Add(current); current = piece; }
            }
            if (current.Length > 0) lines.Add(current);
            if (lines.Count == 0) lines.Add(string.Empty);

            if (lines.Count > maxLines)
            {
                lines = lines.Take(maxLines).ToList();
                string last = lines[^1];
                lines[^1] = (last.Length >= maxChars ? last[..(maxChars - 1)] : last) + "…";
            }
            return lines;
        }

        // ---------- Excel files ----------

        // One sheet per question with its counts, and an overview of all of them
        public byte[] ChartsWorkbook(List<QuestionChart> charts)
        {
            using var workbook = new XLWorkbook();
            var overview = workbook.Worksheets.Add("Overview");
            Header(overview, 1, "Question", "Text", "Answered", "Answers hidden");

            for (int i = 0; i < charts.Count; i++)
            {
                var chart = charts[i];
                int r = i + 2;
                overview.Cell(r, 1).Value = $"Q{chart.Number}";
                overview.Cell(r, 2).Value = chart.QuestionText;
                overview.Cell(r, 3).Value = chart.AnsweredCount;
                overview.Cell(r, 4).Value = chart.HiddenBarCount;

                var sheet = workbook.Worksheets.Add($"Q{chart.Number}");
                sheet.Cell(1, 1).Value = chart.QuestionText;
                sheet.Cell(1, 1).Style.Font.Bold = true;
                Header(sheet, 3, "Answer", "Respondents", "Share of those who answered");

                int row = 4;
                foreach (var bar in chart.Bars)
                {
                    sheet.Cell(row, 1).Value = bar.Label;
                    sheet.Cell(row, 2).Value = bar.Count;
                    sheet.Cell(row, 3).Value = bar.Percent / 100;
                    sheet.Cell(row, 3).Style.NumberFormat.Format = "0.0%";
                    row++;
                }

                row++;
                sheet.Cell(row, 1).Value = "Respondents who answered";
                sheet.Cell(row, 2).Value = chart.AnsweredCount;
                if (chart.HiddenBarCount > 0)
                    sheet.Cell(row + 1, 1).Value = $"{chart.HiddenBarCount} answer(s) hidden: chosen by fewer than {chart.MinRespondents} respondents";
                if (chart.AllowMultipleAnswers)
                    sheet.Cell(row + 2, 1).Value = "Several answers were allowed, so shares add up to more than 100%";
                sheet.Columns().AdjustToContents();
            }

            overview.Columns().AdjustToContents();
            return Save(workbook);
        }

        // One analysis table as shares and as counts; hidden cells stay hidden
        public byte[] TableWorkbook(CrossTable table, string title, string subtitle, string rowHeader)
        {
            using var workbook = new XLWorkbook();

            foreach (var (name, asShare) in new[] { ("Share", true), ("Count", false) })
            {
                var sheet = workbook.Worksheets.Add(name);
                sheet.Cell(1, 1).Value = title;
                sheet.Cell(1, 1).Style.Font.Bold = true;
                if (!string.IsNullOrEmpty(subtitle))
                    sheet.Cell(2, 1).Value = subtitle;

                var header = new List<string> { rowHeader, "Details", "Respondents" };
                header.AddRange(table.Categories);
                Header(sheet, 4, header.ToArray());

                int r = 5;
                foreach (var row in table.Rows)
                {
                    sheet.Cell(r, 1).Value = row.Label;
                    sheet.Cell(r, 2).Value = row.Detail;
                    sheet.Cell(r, 3).Value = row.Respondents;
                    for (int c = 0; c < row.Cells.Count; c++)
                    {
                        var cell = row.Cells[c];
                        var target = sheet.Cell(r, 4 + c);
                        if (cell.Suppressed)
                            target.Value = $"<{table.MinRespondents}";
                        else if (asShare)
                        {
                            target.Value = cell.Percent / 100;
                            target.Style.NumberFormat.Format = "0.0%";
                        }
                        else
                            target.Value = cell.Count;
                    }
                    r++;
                }

                r++;
                foreach (string note in Notes(table))
                    sheet.Cell(r++, 1).Value = note;
                sheet.Columns().AdjustToContents();
            }

            return Save(workbook);
        }

        private static void Header(IXLWorksheet sheet, int row, params string[] titles)
        {
            for (int i = 0; i < titles.Length; i++)
            {
                var cell = sheet.Cell(row, i + 1);
                cell.Value = titles[i];
                cell.Style.Font.Bold = true;
                cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#f1f5f9");
            }
        }

        private static byte[] Save(XLWorkbook workbook)
        {
            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }
    }
}
