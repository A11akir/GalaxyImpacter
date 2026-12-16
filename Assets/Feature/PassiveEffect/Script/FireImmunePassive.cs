using System;
using Feature.GameSessionData;

namespace Feature.PassiveEffect.Script
{
    /// <summary>
    /// Огненная неуязвимость: цель не получает урон от огненных карт
    /// (специализация FireMage). Проверка — в HealthReactionSystem.
    /// </summary>
    [Serializable]
    public class FireImmunePassive : PassiveEffectBase, IInvulnerable
    {
        public override void Register(CardAndHealthEntityOwnerData owner) { }
        public override void Unregister() { }

        public override PassiveEffectBase Clone()
        {
            var clone = new FireImmunePassive();
            CopyBaseFields(clone);
            return clone;
        }
    }
}
