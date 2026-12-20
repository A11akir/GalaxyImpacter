using System;
using UnityEngine;

namespace Feature.CardEffect.Script
{
    [Serializable]
    public class BarrageRepeatEffect : CardEffect, IDamageEffect
    {
        public override void Execute(EffectContext context)
        {
            var damageEffect = new DamageEffect();

            int repeatCount = damageEffect.CalculateBarrageDamage(context);
            
            Debug.Log($"BarrageRepeatEffect: Calculated repeat count = {repeatCount}");

            for (int i = 0; i < repeatCount; i++)
            {
                var target = ResolveTargets(context);
                
                var innerContext = new EffectContext
                {
                    Caster = context.Caster,
                    Target = target[0],
                    GameSessionModel = context.GameSessionModel,
                    BattlefieldSystem = context.BattlefieldSystem,
                    CombatSystem = context.CombatSystem,
                    CardData = context.CardData,
                    CurrentEffectsList = context.CurrentEffectsList,
                    EffectIndex = context.EffectIndex,
                    ValueIndex = context.ValueIndex,
                    CritSystem = context.CritSystem,
                    CostSystem = context.CostSystem,
                    UpgradeSystem = context.UpgradeSystem,
                    EventDispatcher = context.EventDispatcher,
                };

                
                damageEffect.Execute(innerContext);
            }
        }
    }
}
