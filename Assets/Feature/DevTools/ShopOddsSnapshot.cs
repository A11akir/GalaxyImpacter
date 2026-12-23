#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using Feature.Card.Script;
using Feature.Hero;
using Feature.ShopGamePlay;

namespace Feature.DevTools
{
    // Снимок для инспектора. Не генерирует предложения и не расходует случайные числа.
    public sealed class ShopOddsSnapshot
    {
        private readonly Dictionary<CardStatsData, double> _cards = new();
        private readonly Dictionary<(AllHeroClass, CardRarity), double> _rarities = new();
        public readonly IReadOnlyDictionary<AllHeroClass, ShopClassWeights> Weights;
        public readonly double TotalWeight;

        public ShopOddsSnapshot(ShopCardOfferSystem offers, IReadOnlyDictionary<AllHeroClass, ShopClassWeights> weights)
        {
            Weights = weights;
            TotalWeight = weights.Values.Sum(w => w.ClassWeight);
            foreach (var pair in weights)
            {
                for (var rarity = CardRarity.Common; rarity <= CardRarity.Primordial; rarity++)
                {
                    double chance = ClassChance(pair.Key) * pair.Value.RarityChance(rarity);
                    if (chance <= 0) continue;

                    // При пустой редкости магазин выдаёт карту ниже. Учитываем реальный результат.
                    var pool = offers.GetCandidates(pair.Key, rarity);
                    if (pool.Count == 0) continue;
                    var actual = pool[0].Rarity;
                    _rarities[(pair.Key, actual)] = RarityChance(pair.Key, actual) + chance;
                    _rarities[(AllHeroClass.All, actual)] = RarityChance(AllHeroClass.All, actual) + chance;
                    foreach (var card in pool)
                        _cards[card] = CardChance(card) + chance / pool.Count;
                }
            }
        }

        public double ClassChance(AllHeroClass heroClass) =>
            TotalWeight > 0 && Weights.TryGetValue(heroClass, out var w) ? w.ClassWeight / TotalWeight : 0;

        public double RarityChance(AllHeroClass heroClass, CardRarity rarity) =>
            _rarities.TryGetValue((heroClass, rarity), out var chance) ? chance : 0;

        public double CardChance(CardStatsData card) => _cards.TryGetValue(card, out var chance) ? chance : 0;

        public static double PerRefresh(double perSlot) =>
            1 - Math.Pow(1 - perSlot, ShopCardOfferSystem.OfferedCardsCount);
    }
}
#endif
