using System;
using Feature.PassiveEffect.Script;
using Feature.GameSessionData;
using UnityEngine;

namespace Feature.CardEffect.Script
{
    [Serializable]
    public class TurnStartEffectPassive : TurnTriggerEffectPassiveBase
    {
        [SerializeField] private bool _triggerOnApply;

        public override TurnTriggerTiming Timing => TurnTriggerTiming.TurnStart;

        public TurnStartEffectPassive() => Duration = PassiveEffect.Script.DurationType.Permanent;

        public override void Register(CardAndHealthEntityOwnerData owner)
        {
            if (_triggerOnApply) TriggerEffects();
        }

        public override PassiveEffectBase Clone()
        {
            var clone = new TurnStartEffectPassive { Effects = Effects, _triggerOnApply = _triggerOnApply };
            CopyBaseFields(clone);
            return clone;
        }
    }
}
