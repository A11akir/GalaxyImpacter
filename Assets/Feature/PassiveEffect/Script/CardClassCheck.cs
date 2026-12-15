using Feature.Hero;
using Feature.GoogleSheets;
using Feature.CardEffect.Script;

namespace Feature.PassiveEffect.Script
{
    public static class CardClassCheck
    {
        // У собственных заклинаний существ специализация может быть пустой.
        public static bool IsFire(CardStatsData card) =>
            Has(card, AllHeroClass.FireMage) ||
            (card is SpellCardData spell && spell.Effects != null && spell.Effects.Exists(e => e is DragonFlameEffect));

        public static bool Has(CardStatsData card, AllHeroClass heroClass) =>
            card != null && card.Specialization != null && card.Specialization.Contains(heroClass);
    }
}
