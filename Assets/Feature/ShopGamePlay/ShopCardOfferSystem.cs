using System.Collections.Generic;
using System.Linq;
using Feature.Card.Script;
using Feature.Data;
using Feature.GameSessionData;
using Feature.Hero;
using UnityEngine;

namespace Feature.ShopGamePlay
{
    public class ShopCardOfferSystem
    {
        private readonly GameData _gameData;
        private readonly GameSessionModel _gameSessionModel;
        public const int OfferedCardsCount = 6;
        public const int CardsPerComponent = 3;
        private static readonly BaseHeroClass[] BaseClasses = (BaseHeroClass[])System.Enum.GetValues(typeof(BaseHeroClass));

        public ShopCardOfferSystem(GameData gameData, GameSessionModel gameSessionModel)
        {
            _gameData = gameData;
            _gameSessionModel = gameSessionModel;
        }

        public List<CardStatsData> GenerateLevelUpOffers(LevelUpCardShopSystem levelUp)
        {
            var deck = _gameSessionModel.PlayerHero.MainHeroEntity().BaseDeck;
            var cards = deck.Where(levelUp.CanUpgrade).ToList();
            int count = Mathf.Min(OfferedCardsCount, cards.Count);

            for (int i = 0; i < count; i++)
            {
                int index = Random.Range(i, cards.Count);
                (cards[i], cards[index]) = (cards[index], cards[i]);
            }

            return cards.GetRange(0, count);
        }

        public List<CardStatsData> GenerateCardOffers()
        {
            var weights = GetClassWeights();
            var offers = new List<CardStatsData>(OfferedCardsCount);
            if (weights.Count == 0) return offers;

            float total = weights.Values.Sum(entry => entry.ClassWeight);
            for (int i = 0; i < OfferedCardsCount; i++)
            {
                var heroClass = RollClass(weights, total);
                var rarity = weights[heroClass].RollRarity();
                var cards = GetCandidates(heroClass, rarity);
                if (cards.Count > 0) offers.Add(cards[Random.Range(0, cards.Count)]);
            }

            return offers;
        }

        public Dictionary<AllHeroClass, ShopClassWeights> GetClassWeights()
        {
            var player = _gameSessionModel.PlayerHero;
            var purchases = player.HeroClassPurchaseCount;
            var weights = new Dictionary<AllHeroClass, ShopClassWeights>();

            foreach (var baseClass in BaseClasses)
            {
                if (baseClass == BaseHeroClass.All) continue;
                var heroClass = ComboClassRequirements.ToAllHeroClass(baseClass);
                if (_gameData.GetCardsByClass(heroClass).Count == 0) continue;
                weights.Add(heroClass, new ShopClassWeights(purchases, heroClass));
            }

            // Доступ определяется текущей колодой, прогресс редкости сохраняется на весь забег.
            var counts = HeroClassLevel.CountDeckClasses(player.MainHeroEntity().BaseDeck);
            foreach (var pair in ComboClassRequirements.Requirements)
            {
                var required = pair.Value;
                if (required.Count != 2) continue;
                var first = ComboClassRequirements.ToAllHeroClass(required[0]);
                var second = ComboClassRequirements.ToAllHeroClass(required[1]);
                if (!counts.TryGetValue(first, out int a) || a < CardsPerComponent ||
                    !counts.TryGetValue(second, out int b) || b < CardsPerComponent) continue;
                if (!weights.TryGetValue(first, out var firstWeights) ||
                    !weights.TryGetValue(second, out var secondWeights)) continue;

                var combo = ComboClassRequirements.ToAllHeroClass(pair.Key);
                float weight = (firstWeights.HiddenOfferWeight + secondWeights.HiddenOfferWeight) / 2f;
                if (weight <= 0 || _gameData.GetCardsByClass(combo).Count == 0) continue;
                weights.Add(combo, new ShopClassWeights(purchases, combo, weight));
            }
            return weights;
        }

        private static AllHeroClass RollClass(Dictionary<AllHeroClass, ShopClassWeights> weights, float total)
        {
            float roll = Random.Range(0f, total);
            var last = AllHeroClass.All;
            foreach (var entry in weights)
            {
                last = entry.Key;
                roll -= entry.Value.ClassWeight;
                if (roll < 0) return entry.Key;
            }
            return last;
        }

        public List<CardStatsData> GetCandidates(AllHeroClass heroClass, CardRarity rarity)
        {
            var classCards = _gameData.GetCardsByClass(heroClass);
            while (true)
            {
                var cards = classCards.Where(c => c && c.Rarity == rarity).ToList();
                if (cards.Count > 0 || rarity == CardRarity.Common) return cards;
                rarity--;
            }
        }
    }
}
