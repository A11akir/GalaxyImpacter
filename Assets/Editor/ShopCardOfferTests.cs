using System.Collections.Generic;
using System.Linq;
using Feature.Card.Script;
using Feature.Data;
using Feature.DevTools;
using Feature.GameSessionData;
using Feature.GoogleSheets;
using Feature.Hero;
using Feature.ShopGamePlay;
using NUnit.Framework;
using UnityEngine;

public class ShopCardOfferTests
{
    private GameData _data;
    private GameSessionPlayerData _player;
    private BuyCardShopSystem _shop;
    private ShopCardOfferSystem _offers;
    private readonly List<ScriptableObject> _templates = new();
    private Random.State _randomState;
    private CardAndHealthEntityOwnerData Hero => _player.MainHeroEntity();

    [SetUp]
    public void SetUp()
    {
        _randomState = Random.state;
        Random.InitState(2718);
        _data = ScriptableObject.CreateInstance<GameData>();
        _templates.Add(_data);
        foreach (BaseHeroClass baseClass in System.Enum.GetValues(typeof(BaseHeroClass)))
        {
            var heroClass = ComboClassRequirements.ToAllHeroClass(baseClass);
            AddCard<MinionCardData>(heroClass, CardRarity.Common, heroClass);
            AddCard<SpellCardData>(heroClass, CardRarity.Common, heroClass);
            AddCard<SpellCardData>(heroClass, CardRarity.Common, heroClass);
            AddCard<SpellCardData>(heroClass, CardRarity.Hidden, heroClass);
        }
        foreach (var pair in ComboClassRequirements.Requirements)
        {
            var specs = pair.Value.Reverse().Select(c => ComboClassRequirements.ToAllHeroClass(c)).ToArray();
            var rarity = specs.Length == 2 ? CardRarity.Hidden :
                specs.Length == 3 ? CardRarity.Anomalous : CardRarity.Primordial;
            AddCard<SpellCardData>(ComboClassRequirements.ToAllHeroClass(pair.Key), rarity, specs);
        }
        AddCard<SpellCardData>(AllHeroClass.Dragonborn, CardRarity.Anomalous, AllHeroClass.Warrior, AllHeroClass.FireMage);
        AddCard<SpellCardData>(AllHeroClass.Dragonborn, CardRarity.Primordial, AllHeroClass.FireMage, AllHeroClass.Warrior);
        _player = new GameSessionPlayerData();
        var model = new GameSessionModel(_player, new GameSessionPlayerData());
        _shop = new BuyCardShopSystem(model);
        _offers = new ShopCardOfferSystem(_data, model);
    }

    [TearDown]
    public void TearDown()
    {
        foreach (var card in Hero.CardsInDeck.CurrentValue)
            Object.DestroyImmediate(card);
        foreach (var template in _templates) Object.DestroyImmediate(template);
        _templates.Clear();
        Random.state = _randomState;
    }

    private void AddCard<T>(AllHeroClass heroClass, CardRarity rarity, params AllHeroClass[] specs) where T : CardStatsData
    {
        var card = ScriptableObject.CreateInstance<T>();
        _templates.Add(card);
        card.Specialization = new List<AllHeroClass>(specs);
        card.Rarity = rarity;
        _data.GetCardsByClass(heroClass).Add(card);
    }

    private void StartAs(AllHeroClass heroClass)
    {
        Hero._heroName = heroClass.ToString();
        _player.HeroClassData.SetMainClass(heroClass);
        new DeckFillSystem(_data).InitializeDeck(Hero);
        _player.HeroClassPurchaseCount.IncludeStartingDeck(Hero.BaseDeck);
    }

    private void Buy(AllHeroClass heroClass, int count, CardRarity rarity = CardRarity.Common)
    {
        var card = _data.GetCardsByClass(heroClass).First(c => c.Rarity == rarity);
        for (int i = 0; i < count; i++) _shop.BuyCard(card);
    }

    [TestCase(AllHeroClass.FireMage)]
    [TestCase(AllHeroClass.Warrior)]
    [TestCase(AllHeroClass.Monster)]
    public void StartingDeckCountsOnceAndIgnoresNeutralCards(AllHeroClass heroClass)
    {
        StartAs(heroClass);
        _player.HeroClassPurchaseCount.IncludeStartingDeck(Hero.BaseDeck);
        var weights = _offers.GetClassWeights();
        Assert.AreEqual(9, weights.Count);
        Assert.AreEqual(93, weights.Values.Sum(x => x.ClassWeight));
        Assert.AreEqual(13, weights[heroClass].ClassWeight);
        Assert.AreEqual(100, weights[heroClass].Common);
        Assert.AreEqual(27, weights[heroClass].Hidden);
        Assert.AreEqual(0, _player.HeroClassPurchaseCount.GetPurchaseCount(AllHeroClass.All, CardRarity.Common));
    }

    [Test]
    public void ShopOddsMatchIndividualCardsAndSixSlotsWithoutRollingOffers()
    {
        StartAs(AllHeroClass.FireMage);
        var state = Random.state;
        var odds = new ShopOddsSnapshot(_offers, _offers.GetClassWeights());
        double fire = 13d / 93;
        double common = fire * 100 / 127;
        var card = _data.GetCardsByClass(AllHeroClass.FireMage).First(c => c.Rarity == CardRarity.Common);
        Assert.AreEqual(fire, odds.ClassChance(AllHeroClass.FireMage), 1e-7);
        Assert.AreEqual(common, odds.RarityChance(AllHeroClass.FireMage, CardRarity.Common), 1e-7);
        Assert.AreEqual(fire - common, odds.RarityChance(AllHeroClass.All, CardRarity.Hidden), 1e-7);
        Assert.AreEqual(common / 3, odds.CardChance(card), 1e-7);
        Assert.AreEqual(1 - System.Math.Pow(1 - common / 3, 6), ShopOddsSnapshot.PerRefresh(odds.CardChance(card)), 1e-7);
        Assert.AreEqual(1, _templates.OfType<CardStatsData>().Sum(odds.CardChance), 1e-7);
        Assert.AreEqual(state, Random.state);
    }

    [Test]
    public void LastPurchaseComparisonCapturesTheExactPointWhereDragonbornOpens()
    {
        StartAs(AllHeroClass.FireMage);
        ShopOddsSnapshot before = null;
        _shop.BeforePurchase += card => before = new ShopOddsSnapshot(_offers, _offers.GetClassWeights());
        Buy(AllHeroClass.Warrior, 3);
        var after = new ShopOddsSnapshot(_offers, _offers.GetClassWeights());
        Assert.AreEqual(12, before.Weights[AllHeroClass.Warrior].ClassWeight);
        Assert.AreEqual(0, before.ClassChance(AllHeroClass.Dragonborn));
        var dragon = _data.dragonbornCards.First(c => c.Rarity == CardRarity.Hidden);
        Assert.AreEqual(0, before.CardChance(dragon));
        Assert.Greater(after.CardChance(dragon), 0);
        Assert.AreEqual(after.ClassChance(AllHeroClass.Dragonborn), after.CardChance(dragon), 1e-7);
    }

    [Test]
    public void OddsIncludeFallbackToTheRarityActuallyOffered()
    {
        StartAs(AllHeroClass.FireMage);
        _data.GetCardsByClass(AllHeroClass.FireMage).RemoveAll(c => c.Rarity == CardRarity.Hidden);
        var odds = new ShopOddsSnapshot(_offers, _offers.GetClassWeights());
        Assert.AreEqual(0, odds.RarityChance(AllHeroClass.All, CardRarity.Hidden));
        Assert.AreEqual(1, odds.RarityChance(AllHeroClass.All, CardRarity.Common), 1e-7);
        Assert.AreEqual(13d / 93, odds.RarityChance(AllHeroClass.FireMage, CardRarity.Common), 1e-7);
    }

    [Test]
    public void DragonbornAddsTheMeanHiddenWeightWithoutReplacingBaseOffers()
    {
        StartAs(AllHeroClass.FireMage);
        Buy(AllHeroClass.FireMage, 5);
        Buy(AllHeroClass.Warrior, 2);
        Assert.IsFalse(_offers.GetClassWeights().ContainsKey(AllHeroClass.Dragonborn));
        Buy(AllHeroClass.Warrior, 1);
        var weights = _offers.GetClassWeights();
        var combo = weights[AllHeroClass.Dragonborn];
        Assert.AreEqual(18, weights[AllHeroClass.FireMage].ClassWeight);
        Assert.AreEqual(13, weights[AllHeroClass.Warrior].ClassWeight);
        Assert.AreEqual((18f * 52 / 152 + 13f * 27 / 127) / 2, combo.ClassWeight, 0.00001);
        Assert.AreEqual(0.0422985, combo.ClassWeight / weights.Values.Sum(x => x.ClassWeight), 0.00001);

        int seen = 0;
        for (int i = 0; i < 100; i++)
        {
            var cards = _offers.GenerateCardOffers();
            Assert.AreEqual(6, cards.Count);
            foreach (var card in cards.Where(c => _data.dragonbornCards.Contains(c)))
            {
                Assert.AreEqual(CardRarity.Hidden, card.Rarity);
                seen++;
            }
        }
        Assert.Greater(seen, 0);
    }

    [Test]
    public void EachComboPurchaseAddsOneOnlyToItsOwnClassWeight()
    {
        StartAs(AllHeroClass.FireMage);
        Buy(AllHeroClass.FireMage, 5);
        Buy(AllHeroClass.Warrior, 3);
        var before = new ShopOddsSnapshot(_offers, _offers.GetClassWeights());

        foreach (var rarity in new[] { CardRarity.Hidden, CardRarity.Anomalous, CardRarity.Primordial })
        {
            Buy(AllHeroClass.Dragonborn, 1, rarity);
            var after = new ShopOddsSnapshot(_offers, _offers.GetClassWeights());
            foreach (var pair in before.Weights)
            {
                int bonus = pair.Key == AllHeroClass.Dragonborn ? 1 : 0;
                Assert.AreEqual(pair.Value.ClassWeight + bonus, after.Weights[pair.Key].ClassWeight, 1e-6);
            }
            Assert.Greater(after.ClassChance(AllHeroClass.Dragonborn), before.ClassChance(AllHeroClass.Dragonborn));
            before = after;
        }
    }

    [Test]
    public void HigherRaritiesReduceTheHiddenShareAndCommonProgressStopsAtTen()
    {
        StartAs(AllHeroClass.FireMage);
        Buy(AllHeroClass.FireMage, 9);
        Buy(AllHeroClass.FireMage, 1, CardRarity.Hidden);
        Buy(AllHeroClass.Warrior, 3);
        var weights = _offers.GetClassWeights();
        var fire = weights[AllHeroClass.FireMage];
        Assert.AreEqual(23, fire.ClassWeight);
        Assert.AreEqual(55, fire.Hidden);
        Assert.AreEqual(10, fire.Anomalous);
        Assert.AreEqual((23f * 55 / 165 + 13f * 27 / 127) / 2,
            weights[AllHeroClass.Dragonborn].ClassWeight, 0.00001);
    }

    [Test]
    public void RemovingAComponentLocksComboWithoutErasingItsOwnProgress()
    {
        StartAs(AllHeroClass.FireMage);
        Buy(AllHeroClass.Warrior, 3);
        var warrior = Hero.BaseDeck.Last();
        Buy(AllHeroClass.Dragonborn, 1, CardRarity.Hidden);
        var weights = _offers.GetClassWeights();
        var combo = weights[AllHeroClass.Dragonborn];
        Assert.AreEqual(0, combo.Common);
        Assert.AreEqual(100, combo.Hidden);
        Assert.AreEqual(10, combo.Anomalous);
        Assert.AreEqual(0, combo.Primordial);
        Assert.AreEqual(0, weights[AllHeroClass.Warrior].Anomalous);
        Assert.AreEqual(0, weights[AllHeroClass.FireMage].Anomalous);
        Assert.IsTrue(_player.HeroClassData.HasClass(AllHeroClass.Dragonborn));
        _player.HeroClassLevel.RecalculateFromDeck(Hero.BaseDeck);
        Assert.AreEqual(1, _player.HeroClassLevel.GetLevel(AllHeroClass.Dragonborn).CurrentValue);
        Assert.AreEqual(3, _player.HeroClassLevel.GetLevel(AllHeroClass.Warrior).CurrentValue);

        Assert.IsTrue(Hero.RemoveFromCollection(warrior.SourceId));
        Assert.IsFalse(_offers.GetClassWeights().ContainsKey(AllHeroClass.Dragonborn));
        Buy(AllHeroClass.Warrior, 1);
        Assert.AreEqual(10, _offers.GetClassWeights()[AllHeroClass.Dragonborn].Anomalous);
        Buy(AllHeroClass.Dragonborn, 1, CardRarity.Anomalous);
        Buy(AllHeroClass.Dragonborn, 1, CardRarity.Primordial);
        Assert.AreEqual(19, _offers.GetClassWeights()[AllHeroClass.Dragonborn].Primordial);
    }

    [Test]
    public void OnlyPairsOpenEvenWhenEveryBaseClassQualifies()
    {
        StartAs(AllHeroClass.FireMage);
        foreach (var heroClass in _offers.GetClassWeights().Keys)
            if (heroClass != AllHeroClass.FireMage) Buy(heroClass, 3);

        var weights = _offers.GetClassWeights();
        Assert.AreEqual(16, weights.Count);
        foreach (var pair in ComboClassRequirements.Requirements)
        {
            var combo = ComboClassRequirements.ToAllHeroClass(pair.Key);
            Assert.AreEqual(pair.Value.Count == 2, weights.ContainsKey(combo), combo.ToString());
            foreach (var card in _data.GetCardsByClass(combo))
                Assert.AreEqual(combo, ComboClassRequirements.ResolveClass(card.Specialization), card.Name);
        }
    }
}
