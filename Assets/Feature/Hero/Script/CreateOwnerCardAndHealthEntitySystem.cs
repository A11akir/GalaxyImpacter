using System.Collections.Generic;
using Feature.Card.Script;
using Feature.CardEffect.Script;
using Feature.Chakra;
using Feature.Entity.Script;
using Feature.GameSessionData;
using Feature.GoogleSheets;
using Feature.HandLogic;
using Feature.PassiveEffect;
using Feature.PassiveEffect.Script;
using UnityEngine;

namespace Feature.Hero.Script
{
    public class CreateOwnerCardAndHealthEntitySystem
    {
        private readonly HandViewSwitcher _handViewSwitcher;
        private readonly GameSessionModel _gameSessionModel;
        private readonly DeckFillSystem _deckFillSystem;
        private readonly HandDataRepository _handDataRepository;
        private readonly EntityDeathSystem _entityDeathSystem;
        private readonly ChakraManagerSystem _chakraManagerSystem;
        private readonly HandFillSystem _handFillSystem;
        private readonly HeroPowerSystem _heroPowerSystem;
        private readonly HeroPowerPresenter _heroPowerPresenter;
        private readonly CombatSystem.CombatSystem _combatSystem;
        private readonly GameEventDispatcher  _gameEventDispatcher;
        private readonly CritSystem _critSystem;
        private readonly CalculateCardCostSystem _costSystem;
        private readonly CardUpgradeSystem _upgradeSystem;

        private readonly Dictionary<CardAndHealthEntityOwnerData, EntityPresenter> _entityPresenters = new();

        public CreateOwnerCardAndHealthEntitySystem(GameSessionModel gameSessionModel,
            ChakraManagerSystem chakraManagerSystem, HandDataRepository handDataRepository,
            DeckFillSystem deckFillSystem, HandViewSwitcher handViewSwitcher, HandFillSystem handFillSystem,
            EntityDeathSystem entityDeathSystem, HeroPowerSystem heroPowerSystem, HeroPowerPresenter heroPowerPresenter,
            CombatSystem.CombatSystem combatSystem, GameEventDispatcher gameEventDispatcher, CritSystem critSystem,
            CalculateCardCostSystem costSystem,
            CardUpgradeSystem upgradeSystem)
        {
            _gameSessionModel = gameSessionModel;
            _chakraManagerSystem = chakraManagerSystem;
            _handDataRepository = handDataRepository;
            _deckFillSystem = deckFillSystem;
            _handViewSwitcher = handViewSwitcher;
            _handFillSystem = handFillSystem;
            _entityDeathSystem = entityDeathSystem;
            _heroPowerSystem = heroPowerSystem;
            _heroPowerPresenter = heroPowerPresenter;
            _combatSystem = combatSystem;
            _gameEventDispatcher = gameEventDispatcher;
            _critSystem = critSystem;
            _costSystem = costSystem;
            _upgradeSystem = upgradeSystem;
            _entityDeathSystem.OnEntityDied += DisposeEntity;
        }

        public void CreatePlayersEntity(
            IEntityView playerHealthView,
            IEntityView enemyHealthView,
            List<HeroPowerGameplayView> playerHeroPowerViews,
            List<HeroPowerGameplayView> enemyHeroPowerViews,
            List<SpellCardData> heroPowers,
            HandCardViews enemyHandCardViews)
        {
            CreateMainEnemyPlayer(playerHealthView, playerHeroPowerViews, enemyHeroPowerViews, heroPowers);
            CreateMainEnemyEntity(_gameSessionModel.EnemyHero.MainHeroEntity(), enemyHealthView, enemyHandCardViews);

            ApplyHeroPowerPassives(
                _gameSessionModel.EnemyHero.MainHeroEntity(),
                _gameSessionModel.EnemyHero.HeroPowers,
                enemyHeroPowerViews);
        }

        private void CreateMainEnemyPlayer(
            IEntityView playerHealthView,
            List<HeroPowerGameplayView> playerHeroPowerViews,
            List<HeroPowerGameplayView> enemyHeroPowerViews,
            List<SpellCardData> heroPowers)
        {
            var playerEntity = _gameSessionModel.PlayerHero.MainHeroEntity();

            _gameSessionModel.PlayerHero.HeroPowerUsage.Init(heroPowers.Count);

            for (int i = 0; i < heroPowers.Count && i < playerHeroPowerViews.Count; i++)
                _heroPowerSystem.Init(playerEntity, playerHeroPowerViews[i].gameObject, heroPowers[i], _gameSessionModel.PlayerHero, i);

            // 1. заполняем вьюхи
            _heroPowerPresenter.InitPlayer(playerHeroPowerViews, heroPowers.Count);
            _heroPowerPresenter.InitEnemy(enemyHeroPowerViews);

            // 2. создаём EntityPresenter — RegisterOwner здесь же
            CreateEntityPlayer(playerEntity, playerHealthView);

            // 3. теперь SwitchTo найдёт owner в словаре
            _handViewSwitcher.SwitchTo(playerEntity);

            // 4. применяем пассивки
            ApplyHeroPowerPassives(playerEntity, heroPowers, playerHeroPowerViews);
        }       

        private void CreateMainEnemyEntity(
            CardAndHealthEntityOwnerData owner,
            IEntityView healthView,
            HandCardViews handCardViews)
        {
            _deckFillSystem.InitializeDeck(owner);
            _handDataRepository.InitHandRepository(owner, handCardViews, isHidden: true);
            _gameSessionModel.EnemyHero.InitBoard();
            InitEntityCore(owner, healthView);
        }

        public void CreateEntityPlayer(CardAndHealthEntityOwnerData owner, IEntityView entityView)
        {
            _deckFillSystem.InitializeDeck(owner);
            var container = _handViewSwitcher.RegisterOwner(owner);
            _handDataRepository.InitHandRepository(owner, container.HandCardViews);
            _chakraManagerSystem.Init(owner, container.ChakraWindowView);
            InitEntityCore(owner, entityView);
        }

        public void CreateEntityEnemy(CardAndHealthEntityOwnerData owner, IEntityView entityView)
        {
            _deckFillSystem.InitializeDeck(owner);
            InitEntityCore(owner, entityView);
        }

        private void InitEntityCore(CardAndHealthEntityOwnerData owner, IEntityView entityView)
        {

            _handFillSystem.FillEntityHand(owner);
            _chakraManagerSystem.InitEntityChakra(owner);
            _entityDeathSystem.Init(owner);

            _entityPresenters[owner] = new EntityPresenter(
                owner,
                entityView,
                entityView.PassiveEffectsView,
                _heroPowerPresenter,
                _gameSessionModel, _gameEventDispatcher);
        }

        private void ApplyHeroPowerPassives(
            CardAndHealthEntityOwnerData owner,
            List<SpellCardData> heroPowers,
            List<HeroPowerGameplayView> views)
        {
            for (int i = 0; i < heroPowers.Count && i < views.Count; i++) // ← добавил защиту от выхода за границы
            {
                var heroPower = heroPowers[i];
                var view = views[i];

                foreach (var effect in heroPower.Effects)
                {
                    if (effect is AddPassiveEffect addPassive)
                        addPassive.Execute(new EffectContext
                        {
                            Caster = owner,
                            CombatSystem = _combatSystem,
                            GameSessionModel = _gameSessionModel,
                            CardData = heroPower,
                            CritSystem = _critSystem,
                            CostSystem = _costSystem,
                            UpgradeSystem = _upgradeSystem,
                            EventDispatcher = _gameEventDispatcher
                        });
                }
            }
        }

        private void DisposeEntity(CardAndHealthEntityOwnerData victim, CardAndHealthEntityOwnerData killer)
        {
            if (_entityPresenters.TryGetValue(victim, out var presenter))
            {
                presenter.Dispose();
                _entityPresenters.Remove(victim);
            }
        }
    }
}