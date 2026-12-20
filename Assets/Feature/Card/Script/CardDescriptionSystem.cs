using System.Text.RegularExpressions;
using Feature.GoogleSheets;

namespace Feature.Card.Script
{
    public static class CardDescriptionSystem
    {
        // {v1} displays Value1. {v1:+} adds one '+' per level above the first.
        private static readonly Regex ValueToken = new Regex(@"\{v([1-9][0-9]*)(:\+)?\}");

        public static string GetDescription(SpellCardData card)
        {
            var template = card.Description ?? string.Empty;
            if (!template.Contains("{v")) return template;

            var values = card.Values;
            return ValueToken.Replace(template, match =>
            {
                bool showUpgrades = match.Groups[2].Success;
                if (values == null || !int.TryParse(match.Groups[1].Value, out int number) || number > values.Count)
                    return showUpgrades ? string.Empty : "?";

                int value = values[number - 1];
                if (!showUpgrades) return value.ToString();
                return value > 1 ? new string('+', value - 1) : string.Empty;
            });
        }
    }
}
