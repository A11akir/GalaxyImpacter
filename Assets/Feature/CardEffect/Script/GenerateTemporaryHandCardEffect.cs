using System;
using Feature.Card.Script;
using Feature.GameSessionData;
using UnityEngine;
using UnityEngine.Serialization;

namespace Feature.CardEffect.Script
{
    [Serializable]
    public class GenerateTemporaryHandCardEffect : AddCardsToHandEffect
    {
        [SerializeField] private CardScalingSettings _scalingSettings = new() { UpgradeType = CardScalingMode.CardCount };

        [FormerlySerializedAs("_query")] [SerializeField] private CardPickFilter filter = new();

        public override void Execute(EffectContext context)
        {
            var (count, upgrades) = ResolveScaling(context, _scalingSettings);
            AddCards(context, count, _scalingSettings.UpgradeType == CardScalingMode.CardLevel ? upgrades : null);
        }

        protected override CardStatsData GetCard(EffectContext context, CardAndHealthEntityOwnerData target)
        {
            var card = context.CardPoolPickSystem.PickInstance(filter, context);
            if (card != null) card.Origin = CardOrigin.Temporary;
            return card;
        }
    }
}
