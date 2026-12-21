using System;
using System.Collections.Generic;
using UnityEngine;

namespace Feature.CardEffect.Script
{

    [Serializable]
    public class DealDamageCritTrigger : DamageEffect
    {
        [SerializeReference] private List<CardEffect> _onCritEffects = new();

        protected override int ValueSlotCount => base.ValueSlotCount + CountValueSlots(_onCritEffects);

        public override void Execute(EffectContext context)
        {
            ResolveAttack(context, out int damage, out var targets);

            bool isCrit = context.CritSystem.LastResult.IsCrit;

            foreach (var target in targets)
            {
                context.CombatSystem.DealDamage(
                    target,
                    damage,
                    context.Caster,
                    context.CardData,
                    _damageType);
            }

            if (isCrit)
                ExecuteNestedEffects(context, _onCritEffects, base.ValueSlotCount);
        }
    }
}
