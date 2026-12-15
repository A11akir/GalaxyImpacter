using System;
using Feature.CardEffect.Script;
using Feature.Hero;

namespace Feature.PassiveEffect.Script
{
    [Serializable]
    public class FireDamageBonus : DamageBonusAura
    {
        public FireDamageBonus()
        {
            TargetSelection = TargetSelectionType.Self;
            Duration = DurationType.UntilTurnEnd;
        }

        public override int GetDamageBonus(CardStatsData sourceCard)
        {
            if (!CardClassCheck.IsFire(sourceCard)) return 0;
            return base.GetDamageBonus(sourceCard);
        }

        public override PassiveEffectBase Clone()
        {
            var clone = new FireDamageBonus();
            CopyBaseFields(clone);
            return clone;
        }
    }
}
