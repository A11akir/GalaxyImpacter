using System;

namespace Feature.CardEffect.Script
{
    [Serializable]
    public sealed class DamageAndGainHealthEffect : DamageEffect
    {
        public DamageAndGainHealthEffect() => TargetSelection = TargetSelectionType.All;

        public override void Execute(EffectContext context)
        {
            int amount = DealAndSumDamage(context);
            if (amount <= 0 || context.Caster.HealthValue <= 0) return;

            context.Caster.MaxHealth += amount;
            context.Caster.HealthValue += amount;
        }
    }
}
