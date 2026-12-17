using Feature.CardEffect.Script;
using Feature.GoogleSheets;

namespace Feature.Card.Script
{
    public static class SpellCardRules
    {
        public static bool IsAttack(CardStatsData card) =>
            card != null && card is SpellCardData spell &&
            spell.Effects?.Exists(effect => effect is IDamageEffect) == true;

        public static bool IsPassive(SpellCardData spell) =>
            spell != null && spell.Effects is { Count: > 0 } effects &&
            effects.TrueForAll(effect => effect is AddPassiveEffect);

        public static bool ShouldApplyOnSummon(SpellCardData spell) =>
            spell != null && spell.ApplyOnSummon && IsPassive(spell);
    }
}
