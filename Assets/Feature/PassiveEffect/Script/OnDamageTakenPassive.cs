using System;
using Feature.CardEffect.Script;
using Feature.CombatSystem;
using Feature.GameSessionData;
using UnityEngine;

namespace Feature.PassiveEffect.Script
{
    // Реакция после потери HP. Self — владелец, Target — источник урона.
    [Serializable]
    public class OnDamageTakenPassive : PassiveEffectBase, ICardContextConsumer, IGameEventListener<DamageTakenInfo>
    {
        [SerializeReference] private CardEffect.Script.CardEffect _effect;
        private EffectContext _origin;
        private int _effectIndex;
        private int _valueIndex;
        private CardAndHealthEntityOwnerData _owner;
        private bool _executing;

        public void OnAppliedFromCard(EffectContext context)
        {
            _origin = context;
            _effectIndex = context.EffectIndex;
            _valueIndex = context.ValueIndex;
        }

        public override void Register(CardAndHealthEntityOwnerData owner) => _owner = owner;
        public override void Unregister() => _owner = null;

        public void OnEvent(DamageTakenInfo hit)
        {
            if (_executing || _effect == null || _owner != hit.Target || _owner.HealthValue <= 0) return;

            _executing = true;
            try
            {
                _effect.Execute(new EffectContext
                {
                    Caster = _owner,
                    Target = hit.Source,
                    Damage = hit.Amount,
                    EffectIndex = _effectIndex,
                    ValueIndex = _valueIndex,
                    CardData = _origin.CardData,
                    CurrentEffectsList = _origin.CurrentEffectsList,
                    GameSessionModel = _origin.GameSessionModel,
                    CombatSystem = _origin.CombatSystem,
                    BattlefieldSystem = _origin.BattlefieldSystem,
                    CardPoolPickSystem = _origin.CardPoolPickSystem,
                    TurnEffectQueue = _origin.TurnEffectQueue,
                    CritSystem = _origin.CritSystem,
                    CostSystem = _origin.CostSystem,
                    UpgradeSystem = _origin.UpgradeSystem,
                    EventDispatcher = _origin.EventDispatcher
                });
            }
            finally { _executing = false; }
        }

        public override PassiveEffectBase Clone()
        {
            var copy = new OnDamageTakenPassive { _effect = _effect };
            CopyBaseFields(copy);
            return copy;
        }
    }
}
