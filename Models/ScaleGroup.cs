namespace SurveyLens.Models
{
    // Questions that share exactly the same answer options, shown together as one table
    public class ScaleGroup
    {
        // Question indexes (0-based), in survey order
        public List<int> Questions { get; set; } = new();
        public CrossTable Table { get; set; } = new();
    }
}
