using System;
using System.Collections.Generic;
using System.Linq;
using Feature.Battlefield.Script;
using Feature.CardEffect.Script;
using Feature.GameSessionData;
using Feature.GoogleSheets;
using Feature.PassiveEffect;
using Feature.PassiveEffect.Script;
using UnityEngine;

namespace Feature.Card.Script
{
    public class CardCastService
    {
        private readonly GameSessionModel _gameSessionModel;
        private readonly BattlefieldSystem _battlefieldSystem;
        private readonly CombatSystem.CombatSystem _combatSystem;
        private readonly CardPoolPickSystem _cardPoolPickSystem;
        private readonly GameEventDispatcher _eventDispatcher;
        private readonly TurnTriggerEffectQueue _turnTriggerEffectQueue;
        private readonly CritSystem _critSystem;
        private readonly CalculateCardCostSystem _costSystem;
        private readonly CardUpgradeSystem _upgradeSystem;

        public CardCastService(GameSessionModel gameSessionModel,
            BattlefieldSystem battlefieldSystem,
            CombatSystem.CombatSystem combatSystem,
            CardPoolPickSystem cardPoolPickSystem,
            GameEventDispatcher eventDispatcher,
            TurnTriggerEffectQueue turnTriggerEffectQueue,
            CritSystem critSystem,
            CalculateCardCostSystem costSystem,
            CardUpgradeSystem upgradeSystem)
        {
            _gameSessionModel = gameSessionModel;
            _battlefieldSystem = battlefieldSystem;
            _combatSystem = combatSystem;
            _cardPoolPickSystem = cardPoolPickSystem;
            _eventDispatcher = eventDispatcher;
            _turnTriggerEffectQueue = turnTriggerEffectQueue;
            _critSystem = critSystem;
            _costSystem = costSystem;
            _upgradeSystem = upgradeSystem;
        }

        public bool CheckCanCast(CardStatsData card, CardAndHealthEntityOwnerData owner)
        {
            var playerData = _gameSessionModel.GetPlayerDataByOwner(owner);

            if (card.IsHero &&
                playerData.CardsInBoard.CurrentValue.Count > playerData.CardsInBoardMax)
                return false;

            if (owner.Chakra < card.Cost)
                return false;

            return true;
        }

        public void Cast(CardStatsData card, CardAndHealthEntityOwnerData owner, CardAndHealthEntityOwnerData target)
        {
            if (!CheckCanCast(card, owner))
                return;

            // Цель не проходит проверку карты (например, нужно неполное здоровье) — отменяем.
            if (target != null && card is SpellCardData spellCard && spellCard.TargetCheck != null
                && !spellCard.TargetCheck.CanPick(target, owner, _gameSessionModel))
                return;

            owner.Chakra -= card.Cost;

            var cardInHand = owner.CardsInHand.CurrentValue.FirstOrDefault(c => c.id == card.id);
            if (cardInHand != null)
                owner.RemoveCardFromHand(cardInHand);

            if (card is MinionCardData)
            {
                var playerData = _gameSessionModel.GetPlayerDataByOwner(owner);
                _battlefieldSystem.AddCardInBattlefield(playerData, card);
            }
            else if (card is SpellCardData spell)
                ExecuteSpell(spell, owner, target);

            _eventDispatcher.Notify(owner, new CardCastInfo { Caster = owner, Card = card });
        }

        public void ApplySummonPassives(CardAndHealthEntityOwnerData owner)
        {
            foreach (var spell in owner.SpellsList)
                if (SpellCardRules.ShouldApplyOnSummon(spell))
                    ExecuteSpell(spell, owner, owner);
        }

        private void ExecuteSpell(SpellCardData spell, CardAndHealthEntityOwnerData owner, CardAndHealthEntityOwnerData target)
        {
            var context = new EffectContext
            {
                Caster = owner,
                Target = target,
                GameSessionModel = _gameSessionModel,
                BattlefieldSystem = _battlefieldSystem,
                CombatSystem = _combatSystem,
                CardData = spell,
                CurrentEffectsList = spell.Effects,
                CardPoolPickSystem = _cardPoolPickSystem,
                TurnEffectQueue = _turnTriggerEffectQueue,
                CritSystem = _critSystem,
                CostSystem = _costSystem,
                UpgradeSystem = _upgradeSystem,
                EventDispatcher = _eventDispatcher,
            };
            Feature.CardEffect.Script.CardEffect.ExecuteAll(context, spell.Effects);
        }
    }
}
