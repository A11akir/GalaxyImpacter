using System;
using Feature.Card.Script;
using Feature.GameSessionData;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Serialization;

namespace Feature.CardEffect.Script
{
    [Serializable]
    public class GenerateTemporaryHandCardEffect : AddCardsToHandEffect
    {
        public enum UpgradeType
        {
            CardCount = 0,
            CardLevel = 1
        }

        [SerializeField, Tooltip("Card Count — Value задаёт количество карт. Card Level — Value задаёт уровень: 1 — базовая карта, 2 — одно улучшение. Отдельный UpgradeCardEffect в этом режиме игнорируется.")]
        private UpgradeType _upgradeType;

        [SerializeField, ShowIf(nameof(_upgradeType), UpgradeType.CardLevel), Min(1)]
        private int _cardCount = 1;

        [FormerlySerializedAs("_query")] [SerializeField] private CardPickFilter filter = new();

        public override void Execute(EffectContext context)
        {
            if (_upgradeType == UpgradeType.CardLevel)
                AddCards(context, Mathf.Max(1, _cardCount), GetValue(context));
            else
                base.Execute(context);
        }

        protected override CardStatsData GetCard(EffectContext context, CardAndHealthEntityOwnerData target)
        {
            var card = context.CardPoolPickSystem.PickInstance(filter, context);
            if (card != null) card.Origin = CardOrigin.Temporary;
            return card;
        }
    }
}
