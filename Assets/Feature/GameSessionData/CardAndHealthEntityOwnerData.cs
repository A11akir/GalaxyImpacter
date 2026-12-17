using System.Collections.Generic;
using System.Linq;
using Feature.Card.Script;
using Feature.Common;
using Feature.Entity.Script;
using Feature.GoogleSheets;
using Feature.PassiveEffect.Script;
using R3;
using UnityEngine;

namespace Feature.GameSessionData
{
    public class CardAndHealthEntityOwnerData
    {
        //TODO: убрать всю логику в отдельные классы
        public int CountCardsInHand => _cardsInHand.Value.Count;
        private readonly int maxCardsInHandCount = 10;
        public int startCardsInHandToDraw = 4;
        public int startCardsInDeckCount = 10;
        
        public int Cost { get; set; }
        public CardAndHealthEntityOwnerData LastDamageSource { get; set; }
        public List<SpellCardData> SpellsList;

        public PassiveEffectsData PassiveEffects { get; } = new PassiveEffectsData();
        
        private readonly ReactiveProperty<List<CardStatsData>> _cardsInDeck = new(new List<CardStatsData>());
        public ReadOnlyReactiveProperty<List<CardStatsData>> CardsInDeck => _cardsInDeck;

        private readonly ReactiveProperty<List<CardStatsData>> _cardsInHand = new(new List<CardStatsData>(6)); 
        public ReadOnlyReactiveProperty<List<CardStatsData>> CardsInHand => _cardsInHand;
        
        private List<CardStatsData> _baseDeck = new();
        
        public IReadOnlyList<CardStatsData> BaseDeck => _baseDeck;      
        public List<CardStatsData> CardsInHandList
        {
            get => _cardsInHand.Value;
            set => _cardsInHand.Value = value;
        }

        public int StartChakra = 2;

        // Сколько ходов сущность стоит на столе (1 = первый ход на столе).
        public ReactiveProperty<int> TurnsOnBoard = new(1);
        
        private readonly ReactiveProperty<List<CardStatsData>> _cardsInBoard = new(new List<CardStatsData>());
        public ReadOnlyReactiveProperty<List<CardStatsData>> CardsInBoard => _cardsInBoard;
        
        public List<CardStatsData> CardsInBoardList
        {
            get => _cardsInBoard.Value;
            set => _cardsInBoard.Value = value;
        }
        
        private readonly ReactiveProperty<int> _health = new();
        public ReadOnlyReactiveProperty<int> Health => _health;

        public int MaxHealth { get; set; }

        public int HealthValue
        {
            get => _health.Value;
            set => _health.Value = value;
        }
        
        private readonly ReactiveProperty<int> _armor = new(0);

        public ReadOnlyReactiveProperty<int> Armor => _armor;


        public int ArmorValue
        {
            get => _armor.Value;
            set => _armor.Value = Mathf.Max(0, value);
        }

        private readonly ReactiveProperty<int> _shield = new(0);

        public ReadOnlyReactiveProperty<int> Shield => _shield;

        public int ShieldValue
        {
            get => _shield.Value;
            set => _shield.Value = Mathf.Max(0, value);
        }

        /// <summary>Замена прочности щита.</summary>
        public void SetShield(int amount) => ShieldValue = amount;

        /// <summary>Стак прочности щита.</summary>
        public void AddShield(int amount) => ShieldValue += amount;

        public string _heroName;
        
        private readonly ReactiveProperty<int> _chakraCount = new();
        public ReadOnlyReactiveProperty<int> ChakraCount => _chakraCount;

        public int MaxChakraCountBaseIncrease = 8;
        
        public int Chakra
        {
            get => _chakraCount.Value;
            set => _chakraCount.Value = value;
        }

        public string CardId { get; set; }

        public GameSessionModel GameSessionModel { get; set; }

        public Sprite _iconImage;
        
        public void AddCardToDeck(CardStatsData card)
        {
            var currentList = new List<CardStatsData>(_cardsInDeck.Value);
            currentList.Add(card);
            _cardsInDeck.Value = currentList;
        }
        
        
        
        public void RemoveCardFromDeck(CardStatsData card)
        {
            var currentList = new List<CardStatsData>(_cardsInDeck.Value);
            currentList.Remove(card);
            _cardsInDeck.Value = currentList;
        }
        
        public void ClearDeck()
        {
            _cardsInDeck.Value = new List<CardStatsData>();
        }
        
        public void SetBaseDeck(List<CardStatsData> cards)
        {
            _baseDeck = new List<CardStatsData>(cards);
        }

        /// <summary>
        /// Убирает карту из коллекции (BaseDeck) по id записи коллекции.
        /// true — если такая карта была и её убрали.
        /// </summary>
        public bool RemoveFromCollection(string sourceId)
        {
            int index = _baseDeck.FindIndex(c => c != null && c.SourceId == sourceId);
            if (index < 0) return false;

            var newList = new List<CardStatsData>(_baseDeck);
            newList.RemoveAt(index);
            _baseDeck = newList;
            return true;
        }
        
        private void RefillDeckFromBase()
        {
            var refilled = _baseDeck.Select(card => 
            {
                var copy = ScriptableObject.Instantiate(card);
                copy.id = System.Guid.NewGuid().ToString();
                copy.SourceId = card.SourceId ?? card.id;
                return copy;
            }).ToList();
    
            for (int i = refilled.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (refilled[i], refilled[j]) = (refilled[j], refilled[i]);
            }
            _cardsInDeck.Value = refilled;
        
        }
        
        public void DrawCardFromDeck()
        {
            var card = TakeTopCard();
            if (card != null) AddCardToHand(card, CountCardsInHand);
        }

        public CardStatsData TakeTopCard()
        {
            if (_cardsInDeck.Value.Count == 0)
            {
                RefillDeckFromBase();
            }
    
            if (_cardsInDeck.Value.Count == 0)
            {
                return null;
            }

            var deckList = new List<CardStatsData>(_cardsInDeck.Value);
            var drawnCard = deckList[0];
            deckList.RemoveAt(0);
            _cardsInDeck.Value = deckList;
            return drawnCard;
        }

        public void DiscardHand()
        {
            _cardsInHand.Value = new List<CardStatsData>();
        }

        public void AddCardToHand(CardStatsData card, int index)
        {
            if (_cardsInHand.Value.Count >= maxCardsInHandCount) return;
    
            var newList = new List<CardStatsData>(_cardsInHand.Value);
    
            newList.Insert(index, card);
    
            _cardsInHand.Value = newList;
        }
        
        public void RemoveCardFromHand(CardStatsData data)
        {
            var newList = new List<CardStatsData>(_cardsInHand.Value);
    
            newList.Remove(data);
    
            _cardsInHand.Value = newList;
        }
        
        public void SetChakra(int amount)
        {
            _chakraCount.Value = amount;
        }
    }
}
