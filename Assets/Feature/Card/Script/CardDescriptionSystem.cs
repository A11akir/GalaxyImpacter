using System.Text.RegularExpressions;
using Feature.GoogleSheets;

namespace Feature.Card.Script
{
    public static class CardDescriptionSystem
    {
        private static readonly Regex ValueToken = new Regex(@"\{v([0-9]+)\}");

        public static string GetDescription(SpellCardData card)
        {
            var template = card.Description ?? string.Empty;
            if (!template.Contains("{v")) return template;

            var values = card.Values;
            return ValueToken.Replace(template, match =>
            {
                if (values == null || !int.TryParse(match.Groups[1].Value, out int index) || index >= values.Count)
                    return "?";

                return values[index].ToString();
            });
        }
    }
}
