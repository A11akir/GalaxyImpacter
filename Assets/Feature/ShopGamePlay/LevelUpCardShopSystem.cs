using System.Collections.Generic;
using Feature.Card.Script;
using Feature.ShopGamePlay.Script.Currency;
using Feature.GameSessionData;

namespace Feature.ShopGamePlay
{
    public class LevelUpCardShopSystem
    {
        private readonly CurrencyManagerSystem _currency;
        private readonly CardUpgradeSystem _upgrades;
        private readonly Dictionary<string, List<CardUpgradeResult>> _pending = new();

        public LevelUpCardShopSystem(CurrencyManagerSystem currency, CardUpgradeSystem upgrades)
        {
            _currency = currency;
            _upgrades = upgrades;
        }

        private List<CardUpgradeResult> Pending(CardStatsData card) =>
            _pending.TryGetValue(card.SourceId ?? card.id, out var results) ? results : null;

        public bool CanUpgrade(CardStatsData card) =>
            card && CardUpgradeSystem.CanUpgrade(card, Pending(card));

        public int GetLevel(CardStatsData card) =>
            card.Level + (Pending(card)?.Count ?? 0);

        public void ApplyPendingLevels(CardAndHealthEntityOwnerData hero)
        {
            if (_pending.Count == 0) return;
            // Before the first refill the deck and BaseDeck can contain the very same instance.
            var cards = new HashSet<CardStatsData>(hero.BaseDeck);
            cards.UnionWith(hero.CardsInDeck.CurrentValue);
            foreach (var card in cards)
                if (card && Pending(card) is { } results)
                    _upgrades.Apply(card, results);
            _pending.Clear();
        }

        public bool TryLevelUp(CardStatsData card)
        {
            if (!card) return false;
            var pending = Pending(card);
            if (!_upgrades.TryRoll(card, pending, out var result) || !_currency.TrySpend(card.Cost))
                return false;

            if (pending == null)
                _pending[card.SourceId ?? card.id] = pending = new List<CardUpgradeResult>();
            pending.Add(result);
            return true;
        }
    }
}
