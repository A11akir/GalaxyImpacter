using System.Collections.Generic;
using Feature.Card.Script;
using Feature.Entity.Script;
using Feature.GameSessionData;
using Feature.GoogleSheets;
using Feature.ShopGamePlay;
using Feature.ShopGamePlay.Script.Currency;
using NUnit.Framework;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;
using Sirenix.OdinInspector.Editor.ActionResolvers;
using UnityEngine;

public class CardUpgradeTests
{
    private readonly List<CardStatsData> _cards = new();
    private GameSessionModel _model;
    private CalculateCardCostSystem _costs;
    private LevelUpCardShopSystem _shop;
    private CardAndHealthEntityOwnerData Hero => _model.PlayerHero.MainHeroEntity();

    [SetUp]
    public void SetUp()
    {
        _model = new GameSessionModel(new GameSessionPlayerData(), new GameSessionPlayerData());
        var currency = new CurrencyManagerSystem(_model, null, new EntityDeathSystem(_model, null, null));
        _model.PlayerHero.Currency = 20;
        _costs = new CalculateCardCostSystem();
        _shop = new LevelUpCardShopSystem(currency, new CardUpgradeSystem(_costs));
    }

    [TearDown]
    public void TearDown()
    {
        foreach (var card in _cards) Object.DestroyImmediate(card);
        _cards.Clear();
    }

    private T Card<T>(params CardUpgradeData[] rules) where T : CardStatsData
    {
        var card = ScriptableObject.CreateInstance<T>();
        card.BaseCost = 3;
        ((List<CardUpgradeData>)card.Upgrades).AddRange(rules);
        _cards.Add(card);
        return card;
    }

    [Test]
    public void RepeatedPurchasesRespectLimitBeforeTurnAndApplyOnce()
    {
        var spell = Card<SpellCardData>(new CardUpgradeData { Parameter = CardUpgradeType.Value2, Scale = 3, Limit = 9 });
        spell.Values = new() { 1, 5 };
        spell.Description = "{v2}";
        Hero.SetBaseDeck(new() { spell });
        Hero.AddCardToDeck(spell);
        Assert.IsTrue(_shop.TryLevelUp(spell));
        Assert.IsTrue(_shop.TryLevelUp(spell));
        Assert.IsFalse(_shop.TryLevelUp(spell));
        Assert.AreEqual(14, _model.PlayerHero.Currency);
        Assert.AreEqual(2, _shop.GetLevel(spell));
        Assert.AreEqual(0, spell.Level);
        Assert.AreEqual("5", CardDescriptionSystem.GetDescription(spell));
        _shop.ApplyPendingLevels(Hero);
        _shop.ApplyPendingLevels(Hero);
        Assert.AreEqual(2, spell.Level);
        Assert.AreEqual("9", CardDescriptionSystem.GetDescription(spell));
        CollectionAssert.AreEqual(new[] { 1, 9 }, spell.Values);
    }

    [Test]
    public void InvalidOrUnaffordableOffersDoNotCharge()
    {
        var invalid = Card<SpellCardData>(
            new CardUpgradeData { Parameter = CardUpgradeType.Value3 },
            new CardUpgradeData { Parameter = CardUpgradeType.Cost, Weight = 0 },
            new CardUpgradeData { Parameter = CardUpgradeType.Health });
        var minion = Card<MinionCardData>(new CardUpgradeData { Parameter = CardUpgradeType.Spells });
        minion.SpellsList = new() { invalid };
        var expensive = Card<MinionCardData>(new CardUpgradeData { Parameter = CardUpgradeType.Health });
        expensive.BaseCost = 21;
        Hero.SetBaseDeck(new() { invalid, minion, expensive });
        var offers = new ShopCardOfferSystem(null, _model).GenerateLevelUpOffers(_shop);
        CollectionAssert.AreEqual(new[] { expensive }, offers);
        foreach (var card in Hero.BaseDeck) Assert.IsFalse(_shop.TryLevelUp(card));
        Assert.AreEqual(20, _model.PlayerHero.Currency);
        Assert.AreEqual(0, _shop.GetLevel(expensive));
    }

    [Test]
    public void CostRespectsDiscountAndRefilledCopy()
    {
        var spell = Card<SpellCardData>(new CardUpgradeData { Parameter = CardUpgradeType.Cost, Scale = -2, Limit = 1 });
        var copy = Object.Instantiate(spell);
        _cards.Add(copy);
        copy.SourceId = spell.id;
        copy.id = "copy";
        Hero.SetBaseDeck(new() { spell });
        Hero.AddCardToDeck(copy);
        _costs.SetDiscount(copy, this, 1);
        Assert.IsTrue(_shop.TryLevelUp(spell));
        _shop.ApplyPendingLevels(Hero);
        Assert.AreEqual(1, spell.Cost);
        Assert.AreEqual(1, copy.BaseCost);
        Assert.AreEqual(0, copy.Cost);
        _costs.RemoveDiscount(copy, this);
        Assert.AreEqual(1, copy.Cost);
        Assert.IsFalse(_shop.CanUpgrade(spell));
    }

    [Test]
    public void InspectorAndRollUseTheSameCategoryWeights()
    {
        var spell = Card<SpellCardData>(
            new CardUpgradeData { Parameter = CardUpgradeType.Value1, Weight = 1 },
            new CardUpgradeData { Parameter = CardUpgradeType.Value2, Weight = 3 });
        spell.Values = new() { 1, 2 };
        var minion = Card<MinionCardData>(
            new CardUpgradeData { Parameter = CardUpgradeType.Health, Weight = 25 },
            new CardUpgradeData { Parameter = CardUpgradeType.Spells, Weight = 75 });
        minion.SpellsList = new() { spell };
        using (var tree = PropertyTree.Create(minion))
        {
            tree.UpdateTree();
            var property = tree.GetPropertyAtPath("_upgrades");
            var action = ActionResolver.Get(property, property.GetAttribute<OnInspectorGUIAttribute>().Prepend);
            Assert.IsNull(action.ErrorMessage);
            action.DoAction(0);
            Assert.AreEqual(0.25.ToString("0.##%"), minion.Upgrades[0].Chance);
            Assert.AreEqual(0.75.ToString("0.##%"), minion.Upgrades[1].Chance);
        }

        var state = Random.state;
        try
        {
            Random.InitState(405);
            var system = new CardUpgradeSystem(_costs);
            int health = 0, firstValue = 0;
            for (int i = 0; i < 4000; i++)
            {
                Assert.IsTrue(system.TryRoll(minion, null, out var result));
                if (result.Parameter == CardUpgradeType.Health) health++;
                if (result.Parameter == CardUpgradeType.Value1) firstValue++;
            }
            Assert.That(health, Is.InRange(850, 1150));
            Assert.That(firstValue, Is.InRange(600, 900));
        }
        finally { Random.state = state; }
    }

    [Test]
    public void MinionOnlyChangesItsOwnSpellAndNeverRollsSpellCost()
    {
        var spell = Card<SpellCardData>(
            new CardUpgradeData { Parameter = CardUpgradeType.Value1, Scale = -2, Limit = 1 },
            new CardUpgradeData { Parameter = CardUpgradeType.Cost, Scale = -1 });
        spell.Values = new() { 4 };
        var minion = Card<MinionCardData>(new CardUpgradeData { Parameter = CardUpgradeType.Spells });
        minion.SpellsList = new() { spell };
        var other = Object.Instantiate(minion);
        _cards.Add(other);
        other.id = "other";
        Hero.SetBaseDeck(new() { minion, other });
        Assert.IsTrue(_shop.TryLevelUp(minion));
        Assert.IsTrue(_shop.TryLevelUp(minion));
        Assert.IsFalse(_shop.CanUpgrade(minion));
        _shop.ApplyPendingLevels(Hero);
        var upgraded = minion.SpellsList[0];
        _cards.Add(upgraded);
        Assert.AreEqual(1, upgraded.Values[0]);
        Assert.AreEqual(2, upgraded.Level);
        Assert.AreEqual(2, minion.Level);
        Assert.AreSame(spell, other.SpellsList[0]);
        Assert.AreEqual(4, spell.Values[0]);
        Assert.AreEqual(0, spell.Level);
    }
}
