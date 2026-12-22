namespace SurveyLens.Models
{
    // A drawing as SVG text with its size in pixels, ready to be turned into a PNG
    public record SvgImage(string Svg, int Width, int Height);
}
