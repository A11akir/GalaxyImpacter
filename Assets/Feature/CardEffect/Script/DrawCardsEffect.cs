using System;
using System.Linq;
using Feature.GameSessionData;

namespace Feature.CardEffect.Script
{
    [Serializable]
    public class DrawCardsEffect : AddCardsToHandEffect
    {
        public DrawCardsEffect() => TargetSelection = TargetSelectionType.Self;

        protected override CardStatsData GetCard(EffectContext context, CardAndHealthEntityOwnerData target)
        {
            var card = target.TakeTopCard();
            // До первой перетасовки колода может ссылаться на оригинал из коллекции.
            if (card == null || !HasModifier<UpgradeCardEffect>() || !target.BaseDeck.Contains(card))
                return card;

            var copy = UnityEngine.Object.Instantiate(card);
            copy.SourceId = card.SourceId ?? card.id;
            copy.id = Guid.NewGuid().ToString();
            return copy;
        }
    }
}
