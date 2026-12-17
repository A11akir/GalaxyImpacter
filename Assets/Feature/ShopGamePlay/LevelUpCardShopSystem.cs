using System.Collections.Generic;
using Feature.ShopGamePlay.Script.Currency;
using Feature.GameSessionData;

namespace Feature.ShopGamePlay
{
    public class LevelUpCardShopSystem
    {
        private readonly CurrencyManagerSystem _currency;
        private readonly Dictionary<string, int> _pendingLevels = new();

        public LevelUpCardShopSystem(CurrencyManagerSystem currency)
        {
            _currency = currency;
        }

        public int GetLevel(CardStatsData card) =>
            _pendingLevels.TryGetValue(card.SourceId ?? card.id, out int level) ? level : card.Level;

        public void ApplyPendingLevels(CardAndHealthEntityOwnerData hero)
        {
            if (_pendingLevels.Count == 0) return;

            ApplyLevels(hero.BaseDeck);
            ApplyLevels(hero.CardsInDeck.CurrentValue);
            _pendingLevels.Clear();
        }

        private void ApplyLevels(IEnumerable<CardStatsData> cards)
        {
            foreach (var card in cards)
                if (card && _pendingLevels.TryGetValue(card.SourceId ?? card.id, out int level))
                    card.Level = level;
        }

        public bool TryLevelUp(CardStatsData card)
        {
            if (!_currency.TrySpend(card.Cost)) return false;

            _pendingLevels[card.SourceId ?? card.id] = GetLevel(card) + 1;
            return true;
        }
    }
}
