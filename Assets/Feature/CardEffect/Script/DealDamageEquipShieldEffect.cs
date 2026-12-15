using System;

namespace Feature.CardEffect.Script
{
    [Serializable]
    public class DealDamageEquipShieldEffect : DamageEffect
    {
        public override void Execute(EffectContext context)
        {
            int amount = DealAndSumDamage(context);
            if (amount > 0 && context.Caster.HealthValue > 0)
                context.Caster.SetShield(amount);
        }
    }
}
