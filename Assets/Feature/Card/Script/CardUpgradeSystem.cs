using System;
using System.Collections.Generic;
using Feature.GoogleSheets;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Feature.Card.Script
{
    public class CardUpgradeSystem
    {
        private readonly CalculateCardCostSystem _costs;

        public CardUpgradeSystem(CalculateCardCostSystem costs) => _costs = costs;

#if UNITY_EDITOR
        public static IEnumerable<CardUpgradeType> Parameters(CardStatsData card)
        {
            if (card is MinionCardData) yield return CardUpgradeType.Health;
            if (card is SpellCardData spell)
                for (int i = 0; i < Math.Min(3, spell.Values?.Count ?? 0); i++)
                    yield return (CardUpgradeType)i;
            yield return CardUpgradeType.Cost;
        }

        public static CardUpgradeData NewRule(CardStatsData card)
        {
            if (card is MinionCardData) return new CardUpgradeData { Parameter = CardUpgradeType.Health };
            if (card is SpellCardData spell && spell.Values?.Count > 0) return new CardUpgradeData();
            return new CardUpgradeData { Parameter = CardUpgradeType.Cost, Scale = -1 };
        }

        public static void PreviewChances(CardStatsData card)
        {
            if (card.Upgrades == null) return;
            foreach (var rule in card.Upgrades)
                if (rule != null) rule.Chance = rule.Weight <= 0 ? "0%" : "—";

            double total = 0;
            foreach (var option in Options(card, null)) total += option.Rule.Weight;
            // Only write the current inspector's rows. Referenced spells have their own preview.
            foreach (var option in OwnOptions(card, null, -1))
                option.Rule.Chance = (option.Rule.Weight / total).ToString("0.##%");
        }
#endif

        public static bool CanUpgrade(CardStatsData card, IReadOnlyList<CardUpgradeResult> pending = null)
        {
            foreach (var option in Options(card, pending))
                return true;
            return false;
        }

        public bool TryRoll(CardStatsData card, IReadOnlyList<CardUpgradeResult> pending, out CardUpgradeResult result)
        {
            var options = new List<(CardUpgradeData Rule, CardUpgradeResult Result)>(Options(card, pending));
            result = default;
            if (options.Count == 0) return false;

            result = Pick(options);
            return true;
        }

        public static IEnumerable<(CardUpgradeData Rule, CardUpgradeResult Result)> GetChoices(CardStatsData card)
            => Options(card, null);

        private static CardUpgradeResult Pick(List<(CardUpgradeData Rule, CardUpgradeResult Result)> options)
        {
            double total = 0;
            foreach (var option in options) total += option.Rule.Weight;
            double roll = Random.value * total;
            foreach (var option in options)
            {
                roll -= option.Rule.Weight;
                if (roll < 0) return option.Result;
            }
            return options[^1].Result;
        }

        private static IEnumerable<(CardUpgradeData Rule, CardUpgradeResult Result)> Options(
            CardStatsData card, IReadOnlyList<CardUpgradeResult> pending)
        {
            foreach (var option in OwnOptions(card, pending, -1))
                yield return option;

            if (card is not MinionCardData minion || minion.SpellsList == null) yield break;
            for (int i = 0; i < minion.SpellsList.Count; i++)
                foreach (var option in OwnOptions(minion.SpellsList[i], pending, i))
                    yield return option;
        }

        private static IEnumerable<(CardUpgradeData Rule, CardUpgradeResult Result)> OwnOptions(
            CardStatsData card, IReadOnlyList<CardUpgradeResult> pending, int spellIndex)
        {
            if (!card || card.Upgrades == null) yield break;
            foreach (var rule in card.Upgrades)
            {
                if (rule == null || rule.Weight <= 0) continue;
                var type = rule.Parameter;
                if (rule.Scale == 0 || !TryRead(card, type, out int current)) continue;

                // Purchases made this turn already count towards the limit.
                for (int i = (pending?.Count ?? 0) - 1; i >= 0; i--)
                {
                    var previous = pending[i];
                    if (previous.Parameter != type || previous.SpellIndex != spellIndex) continue;
                    current = previous.Value;
                    break;
                }

                long next = (long)current + rule.Scale;
                if (rule.Scale > 0)
                    next = Math.Min(next, rule.Limit <= 0 ? int.MaxValue : rule.Limit);
                else
                    next = Math.Max(next, Math.Max(rule.Limit, type == CardUpgradeType.Health ? 1 : 0));

                if (rule.Scale > 0 ? next <= current : next >= current) continue;
                yield return (rule, new CardUpgradeResult(type, (int)next, spellIndex));
            }
        }

        public static bool TryRead(CardStatsData card, CardUpgradeType type, out int value)
        {
            value = 0;
            if (type == CardUpgradeType.Cost) value = card.BaseCost;
            else if (card is SpellCardData spell && type <= CardUpgradeType.Value3)
            {
                if (spell.Values == null || (uint)type >= spell.Values.Count) return false;
                value = spell.Values[(int)type];
            }
            else if (card is MinionCardData minion && type == CardUpgradeType.Health) value = minion.Health;
            else return false;
            return true;
        }

        public void ApplyRandom(CardStatsData card, int count)
        {
            if (count <= 0) return;

            var results = new List<CardUpgradeResult>();
            while (results.Count < count && TryRoll(card, results, out var result))
                results.Add(result);

            Apply(card, results);
        }

        public void Apply(CardStatsData card, IReadOnlyList<CardUpgradeResult> results)
        {
            var minion = card as MinionCardData;
            HashSet<int> copiedSlots = null;
            foreach (var result in results)
            {
                var target = card;
                if (result.SpellIndex >= 0)
                {
                    int index = result.SpellIndex;
                    if (copiedSlots == null)
                    {
                        copiedSlots = new HashSet<int>();
                        minion.SpellsList = new List<SpellCardData>(minion.SpellsList);
                    }
                    if (copiedSlots.Add(index))
                        minion.SpellsList[index] = ScriptableObject.Instantiate(minion.SpellsList[index]);
                    target = minion.SpellsList[index];
                    target.Level++;
                }
                switch (result.Parameter)
                {
                    case CardUpgradeType.Cost: _costs.SetBaseCost(target, result.Value); break;
                    case CardUpgradeType.Health: minion.Health = result.Value; break;
                    default: ((SpellCardData)target).Values[(int)result.Parameter] = result.Value; break;
                }
                card.Level++;
            }
        }
    }
}
