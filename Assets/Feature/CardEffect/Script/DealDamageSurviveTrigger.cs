using System;
using System.Collections.Generic;
using UnityEngine;

namespace Feature.CardEffect.Script
{
    [Serializable]
    public class DealDamageSurviveTrigger : DamageEffect
    {
        [SerializeReference] private List<CardEffect> _onSurviveEffects = new();

        public override void Execute(EffectContext context)
        {
            ResolveAttack(context, out int damage, out var targets);
            foreach (var target in targets)
            {
                if (target == null || target.HealthValue <= 0) continue;
                bool lethal = context.CombatSystem.DealDamage(
                    target, damage, context.Caster, context.CardData, _damageType);
                if (lethal || target.HealthValue <= 0) continue;

                for (int i = 0; i < _onSurviveEffects.Count; i++)
                {
                    var effect = _onSurviveEffects[i];
                    if (effect == null) continue;
                    ExecuteInSlot(context, ValueSlotCount + i, slot =>
                    {
                        slot.Target = target;
                        effect.Execute(slot);
                    });
                }
            }
        }
    }
}
