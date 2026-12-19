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
        public static void PreviewChances(CardStatsData card)
        {
            if (card.Upgrades == null) return;
            foreach (var rule in card.Upgrades)
                if (rule != null) rule.Chance = "—";

            double total = 0;
            foreach (var option in Options(card, null)) total += option.Rule.Weight;
            foreach (var option in Options(card, null))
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
            if (result.Parameter == CardUpgradeType.Spells)
            {
                options.Clear();
                options.AddRange(SpellOptions((MinionCardData)card, pending));
                result = Pick(options);
            }
            return true;
        }

        public static IEnumerable<(CardUpgradeData Rule, CardUpgradeResult Result)> GetChoices(CardStatsData card)
        {
            foreach (var option in Options(card, null))
            {
                if (option.Result.Parameter != CardUpgradeType.Spells)
                    yield return option;
                else
                    foreach (var spell in SpellOptions((MinionCardData)card, null))
                        yield return spell;
            }
        }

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
            CardStatsData card, IReadOnlyList<CardUpgradeResult> pending, int spellIndex = -1)
        {
            if (!card || card.Upgrades == null) yield break;
            foreach (var rule in card.Upgrades)
            {
                if (rule == null || rule.Weight <= 0) continue;
                var type = rule.Parameter;
                if (type == CardUpgradeType.Spells)
                {
                    if (card is MinionCardData minion)
                    {
                        foreach (var option in SpellOptions(minion, pending))
                        {
                            yield return (rule, new CardUpgradeResult(type, 0, -1));
                            break;
                        }
                    }
                    continue;
                }

                if (spellIndex >= 0 && type > CardUpgradeType.Value3) continue;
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
                    next = Math.Min(next, rule.Limit < 0 ? int.MaxValue : rule.Limit);
                else
                    next = Math.Max(next, Math.Max(rule.Limit, type == CardUpgradeType.Health ? 1 : 0));

                if (rule.Scale > 0 ? next <= current : next >= current) continue;
                yield return (rule, new CardUpgradeResult(type, (int)next, spellIndex));
            }
        }

        private static IEnumerable<(CardUpgradeData Rule, CardUpgradeResult Result)> SpellOptions(
            MinionCardData minion, IReadOnlyList<CardUpgradeResult> pending)
        {
            if (minion.SpellsList == null) yield break;
            for (int i = 0; i < minion.SpellsList.Count; i++)
                foreach (var option in Options(minion.SpellsList[i], pending, i))
                    yield return option;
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
            else if (card is MinionCardData minion)
            {
                switch (type)
                {
                    case CardUpgradeType.Health: value = minion.Health; break;
                    case CardUpgradeType.Chakra: value = minion.Chakra; break;
                    case CardUpgradeType.HandCardCount: value = minion.HandCardCount; break;
                    default: return false;
                }
            }
            else return false;
            return true;
        }

        public void Apply(CardStatsData card, IReadOnlyList<CardUpgradeResult> results)
        {
            var minion = card as MinionCardData;
            HashSet<int> copiedSlots = null;
            foreach (var result in results)
            {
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
                    var spell = minion.SpellsList[index];
                    spell.Values[(int)result.Parameter] = result.Value;
                    spell.Level++;
                }
                else
                {
                    switch (result.Parameter)
                    {
                        case CardUpgradeType.Cost: _costs.SetBaseCost(card, result.Value); break;
                        case CardUpgradeType.Health: minion.Health = result.Value; break;
                        case CardUpgradeType.Chakra: minion.Chakra = result.Value; break;
                        case CardUpgradeType.HandCardCount: minion.HandCardCount = result.Value; break;
                        default: ((SpellCardData)card).Values[(int)result.Parameter] = result.Value; break;
                    }
                }
                card.Level++;
            }
        }
    }
}
