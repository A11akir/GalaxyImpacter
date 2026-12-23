using System;
using System.Collections.Generic;
using Feature.GameSessionData;
using UnityEngine;

namespace Feature.CardEffect.Script
{
    [Serializable]
    public abstract class AddCardsToHandEffect : CardEffect
    {
        [SerializeReference] private List<IGeneratedCardModifier> _modifiers = new();

        protected bool HasModifier<T>() where T : IGeneratedCardModifier =>
            _modifiers.Exists(modifier => modifier is T);

        protected override int ValueSlotCount
        {
            get
            {
                int slots = base.ValueSlotCount;
                foreach (var modifier in _modifiers)
                    slots += modifier?.ValueSlotCount ?? 0;
                return slots;
            }
        }

        protected abstract CardStatsData GetCard(EffectContext context, CardAndHealthEntityOwnerData target);

        public override void Execute(EffectContext context) => AddCards(context, GetValue(context));

        protected void AddCards(EffectContext context, int count, int? upgrades = null)
        {
            foreach (var target in ResolveTargets(context))
            {
                if (target == null) continue;
                for (int i = 0; i < count; i++)
                {
                    var card = GetCard(context, target);
                    if (card == null) break;

                    if (upgrades > 0)
                        context.UpgradeSystem.ApplyRandom(card, upgrades.Value);

                    ApplyModifiers(context, card, upgrades.HasValue);
                    target.AddCardToHand(card, target.CountCardsInHand);
                }
            }
        }

        private void ApplyModifiers(EffectContext context, CardStatsData card, bool levelAlreadySet)
        {
            int offset = base.ValueSlotCount;
            foreach (var modifier in _modifiers)
            {
                if (modifier == null) continue;
                // В режиме Card Level не улучшаем карту дважды. Слоты остальных модификаторов сохраняем.
                if (levelAlreadySet && modifier is UpgradeCardEffect)
                {
                    offset += modifier.ValueSlotCount;
                    continue;
                }

                ExecuteInSlot(context, offset, slot =>
                {
                    slot.TargetCard = card;
                    modifier.Execute(slot);
                });
                offset += modifier.ValueSlotCount;
            }
        }
    }
}
