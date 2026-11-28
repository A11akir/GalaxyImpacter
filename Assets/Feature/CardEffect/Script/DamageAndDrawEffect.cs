using System;

namespace Feature.CardEffect.Script
{
    /// <summary>
    /// Наносит урон (с бонусами и критом) и берёт кастеру столько же карт, сколько урона нанёс.
    /// </summary>
    [Serializable]
    public class DamageAndDrawEffect : DamageEffect
    {
        public override void Execute(EffectContext context)
        {
            ResolveAttack(context, out int damage, out var targets);

            foreach (var target in targets)
            {
                context.CombatSystem.DealDamage(
                    target,
                    damage,
                    context.Caster,
                    context.CardData,
                    _damageType);
            }

            for (int i = 0; i < damage; i++)
                context.Caster.DrawCardFromDeck();
        }
    }
}
