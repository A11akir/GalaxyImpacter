using System;
using Feature.CardEffect.Script;
using Feature.CombatSystem;
using Feature.GameSessionData;
using Feature.Hero;
using R3;
using UnityEngine;

namespace Feature.PassiveEffect.Script
{
    [Serializable]
    public class FireDamageBonusWatcher : PassiveEffectBase, IStackablePassive, ICardContextConsumer, IGameEventListener<DamageDealtInfo>, IValueProvider
    {
        [SerializeField] private PassiveEffectConfig _bonusConfig;

        private readonly ReactiveProperty<int> _bonusPerHit = new(0);
        public ReadOnlyReactiveProperty<int> Value => _bonusPerHit;             

        private CardAndHealthEntityOwnerData _owner;

        public void AddBonus(int amount)
        {
            _bonusPerHit.Value += amount; 
        }

        public bool CanStackWith(EffectContext context) => true;

        public void PrepareStack(DurationType duration) { }

        public void OnAppliedFromCard(EffectContext context) =>
            AddBonus(context.CardData.Values[context.ValueIndex]);

        public override void Register(CardAndHealthEntityOwnerData owner)
        {
            _owner = owner;
        }

        public override void Unregister() { }

        public void OnEvent(DamageDealtInfo info)
        {
            if (info.Source != _owner) return;
            if (!info.SourceCard) return;

            // маг огня или комбо маг огня + воин — в обоих случаях в классах карты есть FireMage
            if (!CardClassCheck.Has(info.SourceCard, AllHeroClass.FireMage)) return;

            var bonus = _owner.PassiveEffects.Find<FireDamageBonus>();

            if (bonus == null)
            {
                bonus = new FireDamageBonus { SourceCard = SourceCard, HideView = HideView };
                bonus.SetConfig(_bonusConfig);
                bonus.AddBonus(_bonusPerHit.Value);   // значение до добавления — вьюха сразу покажет итог
                _owner.PassiveEffects.Add(bonus);
            }
            else
            {
                bonus.AddBonus(_bonusPerHit.Value);
            }
        }

        public override PassiveEffectBase Clone()
        {
            var clone = new FireDamageBonusWatcher { _bonusConfig = _bonusConfig };
            CopyBaseFields(clone);
            return clone;
        }
    }
}
