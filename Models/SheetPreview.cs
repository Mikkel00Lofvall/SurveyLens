namespace SurveyLens.Models
{
    // The contents of a sheet, for showing it in the app
    public class SheetPreview
    {
        public string SheetName { get; set; } = string.Empty;
        public List<string> Headers { get; set; } = new();
        public List<List<string>> Rows { get; set; } = new();

        // Number of data rows in the sheet (Rows may hold fewer when the sheet is large)
        public int TotalRows { get; set; }
    }
}
