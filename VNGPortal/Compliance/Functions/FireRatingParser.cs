using System.Text.RegularExpressions;

namespace VNGPortal.Compliance.Functions
{
    public record FireRating(string Criteria, int Minutes);

    public static partial class FireRatingParser
    {
        // EN 13501-2: "REI 60", "EI2 30", "REI-M 90", "EI 30-C", "REI120"
        [GeneratedRegex(@"^\s*(?<crit>[REIW]{1,3})(?<sub>[12](?=[\s-]))?(?:-[A-Za-z]+)?[\s-]*(?<min>\d{1,3})\b", RegexOptions.IgnoreCase)]
        private static partial Regex RatingRegex();

        public static FunctionResult<FireRating> Parse(string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return FunctionResult<FireRating>.Review(null, "Fire rating is empty");
            }

            var match = RatingRegex().Match(text);
            if (!match.Success)
            {
                return FunctionResult<FireRating>.Review(null, $"Fire rating '{text}' is not readable");
            }

            var criteria = match.Groups["crit"].Value.ToUpperInvariant();
            return FunctionResult<FireRating>.Ok(new FireRating(criteria, int.Parse(match.Groups["min"].Value)));
        }
    }
}