// CardEffect.cs — базовый класс получает общую логику выбора целей
using System;
using System.Collections.Generic;
using System.Linq;
using Feature.GameSessionData;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Feature.CardEffect.Script
{
    [Serializable]
    public abstract class CardEffect
    {
        [SerializeField] protected TargetSelectionType TargetSelection = TargetSelectionType.Target;
        [SerializeField] protected bool RandomSingleTarget;

        /// <summary>
        /// Сузить пул целей по фильтру карты (как в генерации карт): редкость,
        /// класс, конкретная карта. Работает поверх TargetSelection.
        /// </summary>
        [SerializeField] protected bool UseTargetFilter;

        [SerializeField, ShowIf(nameof(UseTargetFilter))] protected CardPickFilter TargetFilter = new();

        [SerializeReference] protected List<ITargetModifier> _targetModifiers = new();

        /// <summary>Откуда брать значение эффекта. Пусто — из велью карты (Values).</summary>
        [SerializeReference] protected IEffectValueSource _valueSource;

        /// <summary>
        /// Значение эффекта: из источника, если задан, иначе из велью карты.
        /// </summary>
        protected int GetValue(EffectContext context) =>
            _valueSource != null ? _valueSource.GetValue(context) : context.ValueAtOrDefault(context.ValueIndex);

        // Считываем Value один раз до первого применения, даже если источник меняется во время каста.
        protected (int Count, int Upgrades) ResolveScaling(EffectContext context, CardScalingSettings settings)
        {
            switch (settings.UpgradeType)
            {
                case CardScalingMode.CardCount:
                    return (Math.Max(0, GetValue(context)), 0);
                case CardScalingMode.CardLevel:
                    int level = GetValue(context);
                    return (Math.Max(1, settings.Count), level > 1 ? level - 1 : 0);
                default:
                    return (1, 0);
            }
        }

        public abstract void Execute(EffectContext context);

        /// <summary>
        /// Сколько идущих за этим эффектом эффектов он оборачивает и выполняет сам.
        /// Основной цикл пропускает их, чтобы они не срабатывали дважды. У обычных эффектов — 0.
        /// </summary>
        public virtual int ControlledFollowingCount => 0;

        protected virtual int ValueSlotCount => _valueSource == null ? 1 : 0;

        protected static int CountValueSlots(List<CardEffect> effects)
        {
            int count = 0;
            foreach (var effect in effects)
                count += effect?.ValueSlotCount ?? 1;
            return count;
        }

        protected void ExecuteNestedEffects(EffectContext context, List<CardEffect> effects, int valueOffset)
        {
            if (effects.Count == 0) return;
            var outerEffects = context.CurrentEffectsList;
            try
            {
                context.CurrentEffectsList = effects;
                ExecuteInSlot(context, valueOffset, slot => ExecuteAll(slot, effects, slot.ValueIndex));
            }
            finally
            {
                context.CurrentEffectsList = outerEffects;
            }
        }

        /// <summary>
        /// Выполняет следующие эффекты с учётом того, какие из них занимают слот Values.
        /// </summary>
        protected void ExecuteFollowingEffects(EffectContext context, int count)
        {
            var effects = context.CurrentEffectsList;
            if (effects == null) return;

            int effectIndex = context.EffectIndex;
            int valueOffset = ValueSlotCount;

            for (int offset = 1; offset <= count; offset++)
            {
                int index = effectIndex + offset;
                if (index < 0 || index >= effects.Count) break;

                var effect = effects[index];
                if (effect != null)
                    ExecuteInSlot(context, offset, valueOffset, effect.Execute);
                valueOffset += effect?.ValueSlotCount ?? 1;
            }
        }

        /// <summary>
        /// Выполняет вложенный эффект со смещением и восстанавливает контекст.
        /// </summary>
        protected void ExecuteInSlot(EffectContext context, int offset, Action<EffectContext> body) =>
            ExecuteInSlot(context, offset, offset, body);

        private static void ExecuteInSlot(EffectContext context, int effectOffset, int valueOffset,
            Action<EffectContext> body)
        {
            int savedEffectIndex = context.EffectIndex;
            int savedValueIndex = context.ValueIndex;
            var savedTarget = context.Target;
            var savedTargetCard = context.TargetCard;

            context.EffectIndex = savedEffectIndex + effectOffset;
            context.ValueIndex = savedValueIndex + valueOffset;
            try
            {
                body(context);
            }
            finally
            {
                context.EffectIndex = savedEffectIndex;
                context.ValueIndex = savedValueIndex;
                context.Target = savedTarget;
                context.TargetCard = savedTargetCard;
            }
        }

        /// <summary>
        /// Выполняет эффекты по порядку, учитывая слоты Values и эффекты внутри контейнеров.
        /// </summary>
        public static void ExecuteAll(EffectContext context, IReadOnlyList<CardEffect> effects, int valueIndex = 0)
        {
            if (effects == null) return;

            int nextEffectIndex = 0;
            for (int i = 0; i < effects.Count; i++)
            {
                var effect = effects[i];
                if (i >= nextEffectIndex && effect != null)
                {
                    context.EffectIndex = i;
                    context.ValueIndex = valueIndex;
                    effect.Execute(context);
                    nextEffectIndex = i + effect.ControlledFollowingCount + 1;
                }

                valueIndex += effect?.ValueSlotCount ?? 1;
            }
        }

        protected List<CardAndHealthEntityOwnerData> ResolveTargets(EffectContext ctx)
        {
            var pool = GetTargetsPool(ctx);
            
            pool = RemoveRepeatTargetIfNeed(ctx, pool);

            pool = GetRandomTargetIfNeed(pool);

            pool = ApplyTargetModifiers(ctx, pool);

            SaveUsedTargets(ctx, pool);

            return pool;
        }

        private List<CardAndHealthEntityOwnerData> ApplyTargetModifiers(EffectContext ctx, List<CardAndHealthEntityOwnerData> pool)
        {
            for (int m = 0; m < _targetModifiers.Count; m++)
            {
                var modifier = _targetModifiers[m];
                if (modifier == null) continue;

                ExecuteInSlot(ctx, 1 + m, ValueSlotCount + m, c =>
                {
                    modifier.ReadValue(c);
                    pool = modifier.ModifyTargets(pool, c);
                });
            }

            return pool;
        }

        private List<CardAndHealthEntityOwnerData> GetRandomTargetIfNeed(List<CardAndHealthEntityOwnerData> pool)
        {
            if (RandomSingleTarget && pool.Count > 0)
                pool = new List<CardAndHealthEntityOwnerData> { pool[UnityEngine.Random.Range(0, pool.Count)]};
            return pool;
        }

        private static void SaveUsedTargets(EffectContext ctx, List<CardAndHealthEntityOwnerData> pool)
        {
            if (ctx.UsedTargets != null)
            {
                foreach (var target in pool)
                    ctx.UsedTargets.Add(target);
            }
        }

        private static List<CardAndHealthEntityOwnerData> RemoveRepeatTargetIfNeed(EffectContext ctx, List<CardAndHealthEntityOwnerData> pool)
        {
            if (ctx.UsedTargets != null && ctx.UsedTargets.Count > 0)
                pool = pool.Where(target => target != null && !ctx.UsedTargets.Contains(target)).ToList();
            return pool;
        }

        /// <summary>Пул целей эффекта по его TargetSelection (используется модификаторами целей).</summary>
        public List<CardAndHealthEntityOwnerData> GetTargetsPool(EffectContext ctx)
        {
            var pool = TargetScopeResolver.Resolve(TargetSelection, ctx.Caster, ctx.Target, ctx.GameSessionModel);

            if (!UseTargetFilter) return pool;

            // Фильтр сужает уже выбранную область (свои/враги/все).
            return pool.Where(owner => MatchesTargetFilter(owner, ctx)).ToList();
        }

        /// <summary>Карта, из которой создано существо. У героя карты нет.</summary>
        private static CardStatsData FindCard(CardAndHealthEntityOwnerData owner, EffectContext ctx)
        {
            var side = ctx.GameSessionModel.GetPlayerDataByOwner(owner);
            if (side == null || owner == side.MainHeroEntity()) return null;

            return side.CardsInBoard.CurrentValue.FirstOrDefault(card => card != null && card.id == owner.CardId);
        }

        private bool MatchesTargetFilter(CardAndHealthEntityOwnerData owner, EffectContext ctx) =>
            ctx.CardPoolPickSystem.MatchesFilter(FindCard(owner, ctx), TargetFilter, ctx);
    }
}
