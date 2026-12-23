using System.Collections.Generic;
using Feature.GameSessionData;
using Feature.Hero;
using UnityEngine;

namespace Feature.ShopGamePlay
{
    public class BuyCardShopSystem
    {
        private readonly GameSessionModel _gameSessionModel;
        public event System.Action<CardStatsData> BeforePurchase;

        public BuyCardShopSystem(GameSessionModel gameSessionModel)
        {
            _gameSessionModel = gameSessionModel;
        }

        public void BuyCard(CardStatsData card)
        {
            BeforePurchase?.Invoke(card);
            AddCardToDeck(card);
        }

        private void AddCardToDeck(CardStatsData card)
        {
            var cardCopy = ScriptableObject.Instantiate(card);
            cardCopy.id = System.Guid.NewGuid().ToString();
            cardCopy.SourceId = cardCopy.id;
    
            var hero = _gameSessionModel.PlayerHero.MainHeroEntity();
    
            var updatedBaseDeck = new List<CardStatsData>(hero.BaseDeck) { cardCopy };
            hero.SetBaseDeck(updatedBaseDeck);
    
            hero.AddCardToDeck(cardCopy);
            AddClassFromCard(card);
        }
    
        private void AddClassFromCard(CardStatsData card)
        {
            var heroClass = ComboClassRequirements.ResolveClass(card.Specialization);
            if (!heroClass.HasValue || heroClass == AllHeroClass.All) return;

            var player = _gameSessionModel.PlayerHero;
            player.HeroClassData.AddClass(heroClass.Value);
            player.HeroClassPurchaseCount.AddPurchase(heroClass.Value, card.Rarity);
        }
    }
}
