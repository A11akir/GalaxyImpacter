using System;

namespace Feature.CardEffect.Script
{
    /// <summary>Число случайных улучшений для каждой полученной карты.</summary>
    [Serializable]
    public class UpgradeCardEffect : CardEffect, IGeneratedCardModifier
    {
        int IGeneratedCardModifier.ValueSlotCount => ValueSlotCount;

        public override void Execute(EffectContext context)
        {
            if (context.TargetCard == null) return;
            context.UpgradeSystem.ApplyRandom(context.TargetCard, GetValue(context));
        }
    }
}
