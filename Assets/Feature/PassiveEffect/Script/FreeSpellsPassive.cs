using System;
using System.Collections.Generic;
using Feature.Card.Script;
using Feature.CardEffect.Script;
using Feature.GameSessionData;
using Feature.GoogleSheets;
using R3;

namespace Feature.PassiveEffect.Script
{
    /// <summary>
    /// Несколько заклинаний в руке стоят 0. Скидка «на всю цену» идёт через
    /// CalculateCardCostSystem — когда счётчик кончился, скидка снимается и карта
    /// сама пересчитывает цену с учётом остальных скидок (ничего не запоминаем).
    /// </summary>
    [Serializable]
    public class FreeSpellsPassive : PassiveEffectBase, ICardContextConsumer, IGameEventListener<CardCastInfo>
    {
        private CardAndHealthEntityOwnerData _owner;
        private CalculateCardCostSystem _costSystem;
        private readonly CompositeDisposable _disposables = new();

        private readonly List<CardStatsData> _discounted = new();

        private int _freePerTurn;
        private int _freeLeft;

        public void OnAppliedFromCard(EffectContext context)
        {
            _costSystem = context.CostSystem;
            _freePerTurn = context.Value();
            _freeLeft = _freePerTurn;
        }

        public override void Register(CardAndHealthEntityOwnerData owner)
        {
            _owner = owner;

            // Новые карты в руке тоже получают скидку, пока счётчик не кончился.
            owner.CardsInHand.Subscribe(_ => RefreshHand()).AddTo(_disposables);

            RefreshHand();
        }

        public void OnEvent(CardCastInfo info)
        {
            if (info.Caster != _owner) return;
            if (!IsSpell(info.Card)) return;

            _freeLeft--;

            if (_freeLeft <= 0)
            {
                _freeLeft = 0;
                RestoreDiscounts();
            }
        }

        protected override void OnTurnTick()
        {
            // Новый ход — снова N бесплатных розыгрышей.
            _freeLeft = _freePerTurn;
            RefreshHand();
        }

        public override void Unregister()
        {
            RestoreDiscounts();
            _disposables.Dispose();
        }

        private void RefreshHand()
        {
            if (_freeLeft <= 0)
            {
                RestoreDiscounts();
                return;
            }

            foreach (var card in _owner.CardsInHand.CurrentValue)
            {
                if (!IsSpell(card) || _discounted.Contains(card)) continue;

                _costSystem.SetDiscount(card, this, card.BaseCost);   // скидка на всю цену
                _discounted.Add(card);
            }
        }

        private void RestoreDiscounts()
        {
            foreach (var card in _discounted)
                _costSystem.RemoveDiscount(card, this);

            _discounted.Clear();
        }

        private static bool IsSpell(CardStatsData card) =>
            card is SpellCardData && card is not MinionCardData;

        public override PassiveEffectBase Clone()
        {
            var clone = new FreeSpellsPassive();
            CopyBaseFields(clone);
            return clone;
        }
    }
}
