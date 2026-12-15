using System;
using System.Linq;
using Feature.GameSessionData;
using Feature.PassiveEffect.Script;
using UnityEngine;

namespace Feature.CardEffect.Script
{
    [Serializable]
    public sealed class DragonFlameEffect : DamageEffect
    {
        // Бессмертие и бесконечные цепочки призыва не должны заблокировать игру.
        private const int MaxWaves = 128;

        public DragonFlameEffect() => TargetSelection = TargetSelectionType.All;

        public override void Execute(EffectContext context)
        {
            var caster = context.Caster;
            var data = caster.PassiveEffects;
            var previous = data.Find<FireDamageBonus>();
            int initialBonus = previous?.Value.CurrentValue ?? 0;
            FireDamageBonusWatcher temporary = null;
            try
            {
                if (data.Find<FireDamageBonusWatcher>() == null)
                {
                    temporary = new FireDamageBonusWatcher { SourceCard = context.CardData, HideView = true };
                    temporary.AddBonus(1);
                    data.Add(temporary);
                }

                for (int wave = 0; wave < MaxWaves; wave++)
                {
                    // Один расчёт урона на волну. Накопленное Прожигание усиливает следующую.
                    ResolveAttack(context, out int damage, out var targets);
                    foreach (var target in targets.Distinct())
                    {
                        if (caster.HealthValue <= 0) return;
                        if (target == null || target == caster || target.HealthValue <= 0) continue;
                        context.CombatSystem.DealDamage(target, damage, caster, context.CardData, _damageType);
                    }

                    var model = context.GameSessionModel;
                    if (caster.HealthValue <= 0 || model.PlayerHero.MainHeroEntity().HealthValue <= 0 ||
                        model.EnemyHero.MainHeroEntity().HealthValue <= 0 || !HasOtherMinions(model, caster))
                        return;
                }

                Debug.LogWarning("Dragon Flame: достигнут предел волн урона.");
            }
            finally
            {
                if (temporary != null && data.ActivePassives.CurrentValue.Contains(temporary))
                    data.Remove(temporary);

                var current = data.Find<FireDamageBonus>();
                if (current != null && previous == null)
                    data.Remove(current);
                else if (current != null && current == previous && current.Value.CurrentValue > initialBonus)
                    current.AddBonus(initialBonus - current.Value.CurrentValue);
            }
        }

        private static bool HasOtherMinions(GameSessionModel model, CardAndHealthEntityOwnerData caster) =>
            model.PlayerHero.Minions.Concat(model.EnemyHero.Minions)
                .Any(owner => owner != caster && owner.HealthValue > 0);
    }
}
