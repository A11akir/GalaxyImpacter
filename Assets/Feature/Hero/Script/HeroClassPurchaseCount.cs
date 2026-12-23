using System.Collections.Generic;
using Feature.Card.Script;

namespace Feature.Hero
{
    public class HeroClassPurchaseCount
    {
        private readonly Dictionary<(AllHeroClass, CardRarity), int> _purchasedCounts = new();
        public bool StartingDeckCounted { get; private set; }

        public void IncludeStartingDeck(IReadOnlyList<CardStatsData> deck)
        {
            if (StartingDeckCounted) return;
            foreach (var card in deck)
            {
                if (!card || card.Origin != CardOrigin.Permanent) continue;
                var heroClass = ComboClassRequirements.ResolveClass(card.Specialization);
                if (heroClass.HasValue && heroClass != AllHeroClass.All)
                    AddPurchase(heroClass.Value, card.Rarity);
            }
            StartingDeckCounted = true;
        }

        public void AddPurchase(AllHeroClass heroClass, CardRarity rarity)
        {
            var key = (heroClass, rarity);
            if (!_purchasedCounts.ContainsKey(key))
                _purchasedCounts[key] = 0;
            _purchasedCounts[key]++;
        }

        public int GetPurchaseCount(AllHeroClass heroClass, CardRarity rarity)
        {
            return _purchasedCounts.TryGetValue((heroClass, rarity), out var count) ? count : 0;
        }
    }
}
