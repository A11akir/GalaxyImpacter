using System;
using Feature.GameSessionData;

namespace Feature.PassiveEffect.Script
{
    /// <summary>Весь исходящий урон владельца становится чистым до расчёта защиты.</summary>
    [Serializable]
    public sealed class PureDamagePassive : PassiveEffectBase
    {
        public override void Register(CardAndHealthEntityOwnerData owner) { }
        public override void Unregister() { }

        public override PassiveEffectBase Clone()
        {
            var copy = new PureDamagePassive();
            CopyBaseFields(copy);
            return copy;
        }
    }
}
