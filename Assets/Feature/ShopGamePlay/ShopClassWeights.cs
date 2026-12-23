using Feature.Card.Script;
using Feature.Hero;
using UnityEngine;

namespace Feature.ShopGamePlay
{
    public readonly struct ShopClassWeights
    {
        public readonly float ClassWeight;
        public readonly int Common;
        public readonly int Hidden;
        public readonly int Anomalous;
        public readonly int Primordial;

        private int Total => Common + Hidden + Anomalous + Primordial;

        // Вес Hidden в общем розыгрыше классов, до деления на суммарный вес магазина.
        public float HiddenOfferWeight => ClassWeight * Hidden / Total;

        public float RarityChance(CardRarity rarity)
        {
            int weight = rarity switch
            {
                CardRarity.Common => Common,
                CardRarity.Hidden => Hidden,
                CardRarity.Anomalous => Anomalous,
                CardRarity.Primordial => Primordial,
                _ => 0
            };
            return Total > 0 ? (float)weight / Total : 0f;
        }

        public ShopClassWeights(HeroClassPurchaseCount purchases, AllHeroClass heroClass, float? comboWeight = null)
        {
            int common = purchases.GetPurchaseCount(heroClass, CardRarity.Common);
            int hidden = purchases.GetPurchaseCount(heroClass, CardRarity.Hidden);
            int anomalous = purchases.GetPurchaseCount(heroClass, CardRarity.Anomalous);
            int primordial = purchases.GetPurchaseCount(heroClass, CardRarity.Primordial);

            int purchaseCount = common + hidden + anomalous + primordial;
            ClassWeight = (comboWeight ?? 10f) + purchaseCount;
            Common = comboWeight.HasValue ? 0 : 100;
            Hidden = comboWeight.HasValue ? 100 : CalculateRarityWeight(common);
            Anomalous = CalculateRarityWeight(hidden);
            Primordial = CalculateRarityWeight(anomalous + primordial);
        }

        public CardRarity RollRarity()
        {
            int roll = Random.Range(0, Total);
            if (roll < Common) return CardRarity.Common;
            if (roll < Common + Hidden) return CardRarity.Hidden;
            if (roll < Common + Hidden + Anomalous) return CardRarity.Anomalous;
            return CardRarity.Primordial;
        }

        private static int CalculateRarityWeight(int purchaseCount)
        {
            int weight = 0;
            for (int i = 0; i < purchaseCount && i < 10; i++)
                weight += 10 - i;
            return weight;
        }
    }
}
