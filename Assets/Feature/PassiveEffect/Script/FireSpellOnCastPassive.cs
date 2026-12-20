// FireSpellOnCastPassive.cs — полностью на новой модели
using System;
using Feature.Card.Script;
using Feature.CardEffect.Script;
using Feature.GameSessionData;
using Feature.GoogleSheets;
using UnityEngine;

namespace Feature.PassiveEffect.Script
{
    [Serializable]
    public class FireSpellOnCastPassive : PassiveEffectBase, ICardContextConsumer, IGameEventListener<CardCastInfo>
    {
        [SerializeField] private GenerateTemporaryHandCardEffect _generator;

        private CardAndHealthEntityOwnerData _owner;
        private SpellCardData _sourceCard;
        private int _valueIndex;
        private GameSessionModel _gameSessionModel;
        private CardPoolPickSystem _cardPoolPickSystem;
        private CalculateCardCostSystem _costSystem;
        private CardUpgradeSystem _upgradeSystem;
        private Feature.PassiveEffect.GameEventDispatcher _eventDispatcher;

        public void OnAppliedFromCard(EffectContext context)
        {
            _sourceCard = context.CardData;
            _valueIndex = context.ValueIndex;
            _gameSessionModel = context.GameSessionModel;
            _cardPoolPickSystem = context.CardPoolPickSystem;
            _costSystem = context.CostSystem;
            _upgradeSystem = context.UpgradeSystem;
            _eventDispatcher = context.EventDispatcher;
        }

        public override void Register(CardAndHealthEntityOwnerData owner)
        {
            _owner = owner;
        }

        public override void Unregister() { }

        public void OnEvent(CardCastInfo info)
        {
            if (info.Caster != _owner) return;
            if (info.Card is not SpellCardData) return;
            if (info.Card == _sourceCard) return;

            _generator.Execute(new EffectContext
            {
                Caster = _owner,
                CardData = _sourceCard,
                ValueIndex = _valueIndex,
                CardPoolPickSystem = _cardPoolPickSystem,
                GameSessionModel = _gameSessionModel,
                CostSystem = _costSystem,
                UpgradeSystem = _upgradeSystem,
                EventDispatcher = _eventDispatcher
            });
        }

        public override PassiveEffectBase Clone()
        {
            var clone = new FireSpellOnCastPassive { _generator = _generator };
            CopyBaseFields(clone);
            return clone;
        }
    }
}