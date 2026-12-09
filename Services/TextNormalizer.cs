using System.Text.RegularExpressions;

namespace SurveyLens.Services
{
    public static class TextNormalizer
    {
        public static string Normalize(string? text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            string result = text.Replace("?", "");
            result = Regex.Replace(result, @"\s+", " ");
            return result.Trim().ToLowerInvariant();
        }

        public static bool AreEqual(string? text1, string? text2) => 
            Normalize(text1) == Normalize(text2);
        
    }
}