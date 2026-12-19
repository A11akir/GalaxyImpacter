using System.Collections.Generic;
using System.Linq;
using Feature.Card.Script;
using Feature.GameSessionData;
using Feature.GoogleSheets;
using Sirenix.OdinInspector;
using UnityEngine;
using Zenject;

namespace Feature.DevTools
{
    public partial class CheatPanel
    {
        private enum CardSource { Hand, Deck, LastAdded }

        [Inject] private CardUpgradeSystem _upgrades;
        [Inject] private CalculateCardCostSystem _costs;
        [Inject] private HandDataRepository _hands;

        private readonly Dictionary<CardAndHealthEntityOwnerData, CardStatsData> _lastAdded = new();
        private readonly Dictionary<CardStatsData, UpgradeSnapshot> _handOriginals = new();
        private readonly Dictionary<string, UpgradeSnapshot> _deckOriginals = new();

        [Title("Улучшение карты"), ShowInInspector, LabelText("Источник"), DisableInEditorMode]
        [OnValueChanged(nameof(ClearSelection))]
        private CardSource _source;

        [ShowInInspector, HideIf(nameof(_source), CardSource.LastAdded), LabelText("Карта")]
        [ValueDropdown(nameof(CardChoices), NumberOfItemsBeforeEnablingSearch = 1)]
        [OnValueChanged(nameof(ClearUpgrade))]
        private CardStatsData _selectedCard;

        [ShowInInspector, ShowIf(nameof(_source), CardSource.LastAdded), LabelText("Последняя карта")]
        private string LastCardName => SelectedCard(UpgradeOwner)?.Name ?? "Нет в руке";

        [ShowInInspector, HideIf(nameof(_source), CardSource.Deck), LabelText("Применить к колоде")]
        [Tooltip("Только для карт из колоды. Карты, добавленные читом, остаются в руке.")]
        private bool _applyToDeck;

        [ShowInInspector, LabelText("Случайное улучшение")]
        private bool _randomUpgrade = true;

        [ShowInInspector, HideIf(nameof(_randomUpgrade)), LabelText("Характеристика")]
        [ValueDropdown(nameof(UpgradeChoices), NumberOfItemsBeforeEnablingSearch = 1)]
        private string _upgradeKey;

        [ShowInInspector, Sirenix.OdinInspector.ReadOnly, LabelText("Результат")]
        private string _upgradeStatus;

        private void ClearUpgrade() => _upgradeKey = null;

        private void ClearSelection()
        {
            _selectedCard = null;
            ClearUpgrade();
        }

        private CardAndHealthEntityOwnerData UpgradeOwner =>
            _gameSessionModel != null ? GetTargetOwner() : null;

        private IEnumerable<ValueDropdownItem<CardStatsData>> CardChoices()
        {
            var owner = UpgradeOwner;
            if (owner == null) yield break;
            var cards = _source == CardSource.Deck ? owner.BaseDeck : owner.CardsInHandList;
            for (int i = 0; i < cards.Count; i++)
                if (cards[i])
                    yield return new ValueDropdownItem<CardStatsData>(
                        $"[{i + 1}] {cards[i].Name}  LVL {cards[i].Level}", cards[i]);
        }

        private CardStatsData SelectedCard(CardAndHealthEntityOwnerData owner)
        {
            if (owner == null) return null;
            if (_source == CardSource.Deck)
                return owner.BaseDeck.Contains(_selectedCard) ? _selectedCard : null;

            var card = _selectedCard;
            if (_source == CardSource.LastAdded) _lastAdded.TryGetValue(owner, out card);
            if (!card || !owner.CardsInHandList.Contains(card)) return null;
            if (!_applyToDeck) return card;
            return owner.BaseDeck.FirstOrDefault(c => c && Source(c) == Source(card)) ?? card;
        }

        private static string Source(CardStatsData card) => card.SourceId ?? card.id;

        private static string Key(CardUpgradeData rule, int slot) =>
            $"{slot}:{rule.Parameter}:{rule.Scale}:{rule.Limit}";

        private static string Describe(CardStatsData card, CardUpgradeResult result)
        {
            string prefix = "";
            if (result.SpellIndex >= 0)
            {
                card = ((MinionCardData)card).SpellsList[result.SpellIndex];
                prefix = $"[{result.SpellIndex + 1}] {card.Name} · ";
            }
            CardUpgradeSystem.TryRead(card, result.Parameter, out int current);
            return $"{prefix}{result.Parameter}   {current} → {result.Value}";
        }

        private IEnumerable<ValueDropdownItem<string>> UpgradeChoices()
        {
            var card = SelectedCard(UpgradeOwner);
            foreach (var (rule, result) in CardUpgradeSystem.GetChoices(card))
                yield return new ValueDropdownItem<string>(Describe(card, result), Key(rule, result.SpellIndex));
        }

        [Button("Улучшить карту"), DisableInEditorMode]
        private void UpgradeSelected()
        {
            var owner = UpgradeOwner;
            var card = SelectedCard(owner);
            if (!card)
            {
                _upgradeStatus = "Выбери карту текущего владельца.";
                return;
            }

            if (_randomUpgrade)
            {
                if (_upgrades.TryRoll(card, null, out var roll))
                {
                    ApplyUpgrade(owner, card, roll);
                    return;
                }
            }
            else
            {
                foreach (var (rule, result) in CardUpgradeSystem.GetChoices(card))
                {
                    if (Key(rule, result.SpellIndex) != _upgradeKey) continue;
                    ApplyUpgrade(owner, card, result);
                    return;
                }
            }
            _upgradeStatus = CardUpgradeSystem.CanUpgrade(card)
                ? "Выбери доступную характеристику." : "Нет доступных улучшений.";
        }

        [Button("Улучшить последнюю добавленную"), DisableInEditorMode]
        private void UpgradeLast()
        {
            _source = CardSource.LastAdded;
            UpgradeSelected();
        }

        private void ApplyUpgrade(CardAndHealthEntityOwnerData owner, CardStatsData card, CardUpgradeResult result)
        {
            var description = Describe(card, result);
            var changes = new[] { result };
            bool persist = (_source == CardSource.Deck || _applyToDeck) && owner.BaseDeck.Contains(card);
            if (persist)
            {
                string id = Source(card);
                if (!_deckOriginals.ContainsKey(id)) _deckOriginals[id] = new UpgradeSnapshot(card);
                foreach (var copy in LinkedCards(owner, id))
                {
                    // Switching to deck scope replaces the temporary hand preview.
                    if (_handOriginals.Remove(copy, out var preview)) preview.Restore(copy, _costs);
                    _upgrades.Apply(copy, changes);
                    _hands.RefreshCardView(owner, copy);
                }
            }
            else
            {
                // The first draw may still share the collection's ScriptableObject.
                if (owner.BaseDeck.Contains(card))
                {
                    var deck = owner.BaseDeck.ToList();
                    var original = Instantiate(card);
                    original.SourceId = Source(card);
                    deck[deck.IndexOf(card)] = original;
                    owner.SetBaseDeck(deck);
                }
                if (!_handOriginals.ContainsKey(card)) _handOriginals[card] = new UpgradeSnapshot(card);
                _upgrades.Apply(card, changes);
                _hands.RefreshCardView(owner, card);
            }
            _upgradeStatus = $"{card.Name} · {description} · {(persist ? "колода" : "рука")}";
        }

        private static IEnumerable<CardStatsData> LinkedCards(CardAndHealthEntityOwnerData owner, string id) =>
            owner.BaseDeck.Concat(owner.CardsInDeck.CurrentValue).Concat(owner.CardsInHandList)
                .Where(card => card && Source(card) == id).Distinct();

        [Button("Сбросить улучшения чит-панели"), DisableInEditorMode]
        private void ResetUpgrades()
        {
            var owner = UpgradeOwner;
            var card = SelectedCard(owner);
            if (!card) { _upgradeStatus = "Выбери карту."; return; }
            string id = Source(card);
            if ((_source == CardSource.Deck || _applyToDeck) && _deckOriginals.Remove(id, out var saved))
            {
                foreach (var copy in LinkedCards(owner, id))
                {
                    saved.Restore(copy, _costs);
                    _handOriginals.Remove(copy);
                    _hands.RefreshCardView(owner, copy);
                }
            }
            else if (_handOriginals.Remove(card, out var local))
            {
                local.Restore(card, _costs);
                _hands.RefreshCardView(owner, card);
            }
            else { _upgradeStatus = "Нет улучшений для сброса."; return; }
            _upgradeStatus = $"{card.Name} · восстановлен уровень {card.Level}";
        }

        private sealed class UpgradeSnapshot
        {
            private readonly int _level, _cost, _health, _chakra, _draw;
            private readonly List<int> _values;
            private readonly List<SpellCardData> _spells;

            public UpgradeSnapshot(CardStatsData card)
            {
                _level = card.Level;
                _cost = card.BaseCost;
                if (card is SpellCardData spell) _values = spell.Values?.ToList();
                if (card is MinionCardData minion)
                {
                    _health = minion.Health;
                    _chakra = minion.Chakra;
                    _draw = minion.HandCardCount;
                    _spells = minion.SpellsList?.ToList();
                }
            }

            public void Restore(CardStatsData card, CalculateCardCostSystem costs)
            {
                card.Level = _level;
                if (card is SpellCardData spell) spell.Values = _values?.ToList();
                if (card is MinionCardData minion)
                {
                    minion.Health = _health;
                    minion.Chakra = _chakra;
                    minion.HandCardCount = _draw;
                    minion.SpellsList = _spells?.ToList();
                }
                if (card.BaseCost != _cost) costs.SetBaseCost(card, _cost);
            }
        }
    }
}
