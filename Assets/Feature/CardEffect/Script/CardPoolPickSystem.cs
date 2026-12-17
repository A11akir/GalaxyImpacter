using System.Collections.Generic;
using System.Linq;
using Feature.Card.Script;
using Feature.Data;
using Feature.GameSessionData;
using Feature.GoogleSheets;
using Feature.Hero;
using Feature.Hero.Script;
using UnityEngine;

namespace Feature.CardEffect.Script
{
    /// <summary>
    /// Единственное место, где выбирается карта — и из конфигов, и из руки.
    /// CardPickFilter хранит только настройки, все проверки живут здесь.
    /// </summary>
    public class CardPoolPickSystem
    {
        private readonly GameData _gameData;

        public CardPoolPickSystem(GameData gameData) => _gameData = gameData;

        public CardStatsData Pick(CardPickFilter filter, EffectContext ctx) =>
            PickFrom(GetConfigCandidates(filter, ctx), filter, ctx);

        public CardStatsData PickFromHand(CardAndHealthEntityOwnerData handOwner, CardPickFilter filter, EffectContext ctx) =>
            PickFrom(handOwner.CardsInHand.CurrentValue, filter, ctx);

        /// <summary>
        /// Выбор карты + свежая копия с новым GUID. Общий для генерации в руку и каста.
        /// </summary>
        public CardStatsData PickInstance(CardPickFilter filter, EffectContext ctx)
        {
            var template = Pick(filter, ctx);
            if (template == null) return null;

            var copy = Object.Instantiate(template);
            copy.id = System.Guid.NewGuid().ToString();
            return copy;
        }

        /// <summary>
        /// Подходит ли карта под фильтр. Для фильтра целей: копия существа на поле
        /// сверяется с шаблоном из SpecificCard по имени.
        /// </summary>
        public bool MatchesFilter(CardStatsData card, CardPickFilter filter, EffectContext ctx)
        {
            if (card == null) return false;

            if (filter.SpecificCard.Length > 0)
                return filter.SpecificCard.Any(specific => specific != null && specific.Name == card.Name);

            var requiredClass = ResolveClass(filter, ctx);

            if (!MatchesType(card, filter) || !MatchesClass(card, requiredClass))
                return false;

            return ResolveRarities(filter, ctx, requiredClass).Contains(card.Rarity);
        }

        #region Подбор

        /// <summary>
        /// Общий путь для любого источника: заданная в фильтре карта, иначе случайная из подходящих.
        /// </summary>
        private CardStatsData PickFrom(IEnumerable<CardStatsData> candidates, CardPickFilter filter, EffectContext ctx)
        {
            // Конкретные карты: одна — точечно, несколько — случайная из списка.
            if (filter.SpecificCard.Length > 0)
                return filter.SpecificCard[Random.Range(0, filter.SpecificCard.Length)];

            var requiredClass = ResolveClass(filter, ctx);

            var pool = candidates
                .Where(card => card != null && MatchesType(card, filter) && MatchesClass(card, requiredClass))
                .ToList();

            return pool.Count == 0 ? null : pool[Random.Range(0, pool.Count)];
        }

        /// <summary>
        /// Кандидаты из конфигов: список класса кастующего, урезанный по допустимым редкостям.
        /// </summary>
        private IEnumerable<CardStatsData> GetConfigCandidates(CardPickFilter filter, EffectContext ctx)
        {
            var heroClass = ResolveClass(filter, ctx);
            var allowedRarities = ResolveRarities(filter, ctx, heroClass);

            var cards = filter.ClassSource == ClassSource.BySpecialization
                ? _gameData.allCards
                : _gameData.GetCardsByClass(heroClass);
            return cards.Where(card => card != null && allowedRarities.Contains(card.Rarity));
        }

        #endregion

        #region Проверки

        private AllHeroClass ResolveClass(CardPickFilter filter, EffectContext ctx)
        {
            if (filter.ClassSource is ClassSource.Manual or ClassSource.BySpecialization)
                return filter.ManualClass;

            return ctx.GameSessionModel.GetPlayerDataByOwner(ctx.Caster)?.HeroClassData.MainClass
                   ?? AllHeroClass.All;
        }

        private bool MatchesType(CardStatsData card, CardPickFilter filter) => filter.CardType switch
        {
            CardTypeFilter.SpellOnly  => card is SpellCardData,
            CardTypeFilter.MinionOnly => card is MinionCardData,
            CardTypeFilter.AttackOnly => SpellCardRules.IsAttack(card),
            CardTypeFilter.TargetedSpellOnly => card is SpellCardData spell &&
                spell.TargetType != TargetType.All && spell.TargetType != TargetType.BoardPlace &&
                spell.Effects is { Count: > 0 },
            _                         => true
        };

        private bool MatchesClass(CardStatsData card, AllHeroClass requiredClass) =>
            HeroClassCombos.Matches(requiredClass, card.Specialization);

        private HashSet<CardRarity> ResolveRarities(CardPickFilter filter, EffectContext ctx, AllHeroClass heroClass)
        {
            if (filter.RaritySource == RaritySource.Any)
                return new HashSet<CardRarity> { CardRarity.Common, CardRarity.Hidden, CardRarity.Anomalous, CardRarity.Primordial };

            if (filter.RaritySource == RaritySource.Manual)
                return new HashSet<CardRarity>(filter.ManualRarities);

            var baseDeck = ctx.GameSessionModel.GetPlayerDataByOwner(ctx.Caster).MainHeroEntity().BaseDeck;

            var rarities = baseDeck
                .Where(c => HeroClassCombos.Matches(heroClass, c.Specialization))
                .Select(c => c.Rarity)
                .ToHashSet();

            // Класса нет в деке — берём самую низкую доступную редкость класса
            // (для базовых это Common, для комбо — Hidden, т.к. у них нет Common).
            if (rarities.Count == 0)
            {
                int lowest = _gameData.GetCardsByClass(heroClass)
                    .Where(c => c != null)
                    .Select(c => (int)c.Rarity)
                    .DefaultIfEmpty((int)CardRarity.Common)
                    .Min();

                rarities.Add((CardRarity)lowest);
            }

            return rarities;
        }

        #endregion
    }
}
