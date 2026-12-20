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
using Sirenix.OdinInspector.Editor.ValueResolvers;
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

    [TestCase(0, "")]
    [TestCase(1, "")]
    [TestCase(2, "+")]
    [TestCase(3, "++")]
    [TestCase(4, "+++")]
    public void DescriptionShowsPlusesOnlyAboveFirstLevel(int level, string suffix)
    {
        var spell = Card<SpellCardData>();
        spell.Values = new() { 5, 1, level };
        spell.Description = "{v1} Attack{v3:+} ({v3})";
        Assert.AreEqual($"5 Attack{suffix} ({level})", CardDescriptionSystem.GetDescription(spell));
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
        var minion = Card<MinionCardData>();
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
    public void InspectorFiltersParametersByCardAndValueCount()
    {
        var minion = Card<MinionCardData>(new CardUpgradeData { Parameter = CardUpgradeType.Health });
        var spell = Card<SpellCardData>(new CardUpgradeData());
        spell.Values = new() { 1 };
        CheckParameters(minion, CardUpgradeType.Health, CardUpgradeType.Cost);
        CheckParameters(spell, CardUpgradeType.Value1, CardUpgradeType.Cost);
        spell.Values = new() { 1, 2, 3, 4 };
        CheckParameters(spell, CardUpgradeType.Value1, CardUpgradeType.Value2, CardUpgradeType.Value3, CardUpgradeType.Cost);
        spell.Values.Clear();
        CheckParameters(spell, CardUpgradeType.Cost);
    }

    private static void CheckParameters(CardStatsData card, params CardUpgradeType[] expected)
    {
        using var tree = PropertyTree.Create(card);
        tree.UpdateTree();
        var list = tree.GetPropertyAtPath("_upgrades");
        var add = ValueResolver.Get<CardUpgradeData>(list, list.GetAttribute<ListDrawerSettingsAttribute>().CustomAddFunction);
        Assert.IsNull(add.ErrorMessage);
        Assert.AreEqual(expected[0], add.GetValue().Parameter);
        var field = list.Children[0].Children["Parameter"];
        var dropdown = ValueResolver.Get<IEnumerable<CardUpgradeType>>(field, field.GetAttribute<ValueDropdownAttribute>().ValuesGetter);
        Assert.IsNull(dropdown.ErrorMessage);
        CollectionAssert.AreEqual(expected, dropdown.GetValue());
    }

    [Test]
    public void ChangingWeightInInspectorUpdatesBothChancesWithZeroGrowthLimit()
    {
        var spell = Card<SpellCardData>(
            new CardUpgradeData { Parameter = CardUpgradeType.Value1, Limit = 0 },
            new CardUpgradeData { Parameter = CardUpgradeType.Value2, Limit = 0 });
        spell.Values = new() { 1, 2 };
        using var tree = PropertyTree.Create(spell);
        tree.UpdateTree();
        var weight = tree.GetPropertyAtPath("_upgrades").Children[0].Children["Weight"];
        var action = ActionResolver.Get(weight, weight.GetAttribute<OnValueChangedAttribute>().Action);
        Assert.IsNull(action.ErrorMessage);
        foreach (int value in new[] { 100, 300, 0, 25 })
        {
            weight.ValueEntry.WeakSmartValue = value;
            tree.ApplyChanges();
            action.DoAction(0);
            Assert.AreEqual((value / (100d + value)).ToString("0.##%"), spell.Upgrades[0].Chance);
            Assert.AreEqual((100d / (100d + value)).ToString("0.##%"), spell.Upgrades[1].Chance);
        }
    }

    [Test]
    public void InspectorAndRollUseOnePoolIncludingSpells()
    {
        var spell = Card<SpellCardData>(
            new CardUpgradeData { Parameter = CardUpgradeType.Value1, Weight = 1 },
            new CardUpgradeData { Parameter = CardUpgradeType.Value2, Weight = 3 });
        spell.Values = new() { 1, 2 };
        var minion = Card<MinionCardData>(
            new CardUpgradeData { Parameter = CardUpgradeType.Health, Weight = 2 },
            new CardUpgradeData { Parameter = CardUpgradeType.Cost, Scale = -1, Weight = 2 });
        minion.SpellsList = new() { spell };
        using (var tree = PropertyTree.Create(minion))
        {
            tree.UpdateTree();
            var property = tree.GetPropertyAtPath("_upgrades");
            var action = ActionResolver.Get(property, property.GetAttribute<OnInspectorGUIAttribute>().Prepend);
            Assert.IsNull(action.ErrorMessage);
            action.DoAction(0);
            Assert.AreEqual(0.25.ToString("0.##%"), minion.Upgrades[0].Chance);
            Assert.AreEqual(0.25.ToString("0.##%"), minion.Upgrades[1].Chance);
            Assert.IsNull(spell.Upgrades[0].Chance);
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
            Assert.That(firstValue, Is.InRange(400, 600));
        }
        finally { Random.state = state; }
    }

    [Test]
    public void MinionCanUpgradeItsOwnSpellValuesAndCostWithoutChangingTheTemplate()
    {
        var spell = Card<SpellCardData>(
            new CardUpgradeData { Parameter = CardUpgradeType.Value1, Scale = -2, Limit = 1 },
            new CardUpgradeData { Parameter = CardUpgradeType.Cost, Scale = -1, Limit = 2 });
        spell.Values = new() { 4 };
        var minion = Card<MinionCardData>();
        minion.SpellsList = new() { spell };
        var other = Object.Instantiate(minion);
        _cards.Add(other);
        other.id = "other";
        Hero.SetBaseDeck(new() { minion, other });
        Assert.IsTrue(_shop.TryLevelUp(minion));
        Assert.IsTrue(_shop.TryLevelUp(minion));
        Assert.IsTrue(_shop.TryLevelUp(minion));
        Assert.IsFalse(_shop.CanUpgrade(minion));
        _shop.ApplyPendingLevels(Hero);
        var upgraded = minion.SpellsList[0];
        _cards.Add(upgraded);
        Assert.AreEqual(1, upgraded.Values[0]);
        Assert.AreEqual(2, upgraded.Cost);
        Assert.AreEqual(3, minion.Cost);
        Assert.AreEqual(3, spell.Cost);
        Assert.AreEqual(3, upgraded.Level);
        Assert.AreEqual(3, minion.Level);
        Assert.AreSame(spell, other.SpellsList[0]);
        Assert.AreEqual(4, spell.Values[0]);
        Assert.AreEqual(0, spell.Level);
    }
}
