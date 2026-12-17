using System;
using Feature.GameSessionData;

namespace Feature.PassiveEffect.Script
{
    [Serializable]
    public class DamageImmunityPassive : PassiveEffectBase, IInvulnerable
    {
        public override void Register(CardAndHealthEntityOwnerData owner) { }
        public override void Unregister() { }

        public override PassiveEffectBase Clone()
        {
            var clone = new DamageImmunityPassive();
            CopyBaseFields(clone);
            return clone;
        }
    }
}
