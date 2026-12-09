namespace SurveyLens.Models
{
    public class Answer
    {
        public Guid Id{ get; set; } = Guid.NewGuid();
        public string Text { get; set; } = string.Empty;
    }
}