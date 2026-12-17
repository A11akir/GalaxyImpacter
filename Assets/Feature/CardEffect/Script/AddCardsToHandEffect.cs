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

        protected abstract CardStatsData GetCard(EffectContext context, CardAndHealthEntityOwnerData target);

        public override void Execute(EffectContext context)
        {
            int count = GetValue(context);
            foreach (var target in ResolveTargets(context))
            {
                if (target == null) continue;
                for (int i = 0; i < count; i++)
                {
                    var card = GetCard(context, target);
                    if (card == null) break;

                    ApplyModifiers(context, card);
                    target.AddCardToHand(card, target.CountCardsInHand);
                }
            }
        }

        private void ApplyModifiers(EffectContext context, CardStatsData card)
        {
            for (int i = 0; i < _modifiers.Count; i++)
            {
                var modifier = _modifiers[i];
                if (modifier == null) continue;

                ExecuteInSlot(context, ValueSlotCount + i, slot =>
                {
                    slot.TargetCard = card;
                    modifier.Execute(slot);
                });
            }
        }
    }
}
