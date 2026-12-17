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
        [FormerlySerializedAs("_query")] [SerializeField] private CardPickFilter filter = new();

        protected override CardStatsData GetCard(EffectContext context, CardAndHealthEntityOwnerData target)
        {
            var card = context.CardPoolPickSystem.PickInstance(filter, context);
            if (card != null) card.Origin = CardOrigin.Temporary;
            return card;
        }
    }
}
