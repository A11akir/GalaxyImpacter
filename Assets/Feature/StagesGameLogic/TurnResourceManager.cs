using Feature.Card.Script;
using Feature.Chakra;
using Feature.GameSessionData;
using Feature.Hero;
using Feature.Hero.Script;
using Feature.ShopGamePlay;
using Feature.ShopGamePlay.Script.Currency;

namespace Feature.StagesGameLogic
{
    public class TurnResourceManager
    {
        private readonly ChakraManagerSystem _chakraManager;
        private readonly CurrencyManagerSystem _currencyManager;
        private readonly HeroPowerSystem _heroPowerSystem;
        private readonly HandFillSystem _handFillSystem;
        private readonly GameSessionModel _gameSessionModel;
        private readonly LevelUpCardShopSystem _levelUpCards;

        public TurnResourceManager(ChakraManagerSystem chakraManager, CurrencyManagerSystem currencyManager, HeroPowerSystem heroPowerSystem, HandFillSystem handFillSystem, GameSessionModel gameSessionModel,
            LevelUpCardShopSystem levelUpCards)
        {
            _chakraManager = chakraManager;
            _currencyManager = currencyManager;
            _heroPowerSystem = heroPowerSystem;
            _handFillSystem = handFillSystem;
            _gameSessionModel = gameSessionModel;
            _levelUpCards = levelUpCards;
        }

        public void StartNewTurn()
        {
            _heroPowerSystem.ResetAllHeroPowers();
        
            foreach (var owner in _gameSessionModel.GetAllEntityOwners())
            {
                owner.DiscardHand();
                owner.TurnsOnBoard.Value++;
            }
        
            _levelUpCards.ApplyPendingLevels(_gameSessionModel.PlayerHero.MainHeroEntity());
            _handFillSystem.FillHandDataInDecks();
            _chakraManager.NewTurnUpdate();
            _currencyManager.NewTurnUpdate();
        }
    }
}