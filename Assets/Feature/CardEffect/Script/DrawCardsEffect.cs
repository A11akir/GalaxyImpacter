using System;
using Feature.GameSessionData;

namespace Feature.CardEffect.Script
{
    [Serializable]
    public class DrawCardsEffect : AddCardsToHandEffect
    {
        public DrawCardsEffect() => TargetSelection = TargetSelectionType.Self;

        protected override CardStatsData GetCard(EffectContext context, CardAndHealthEntityOwnerData target) =>
            target.TakeTopCard();
    }
}
