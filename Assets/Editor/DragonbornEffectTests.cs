using System.Collections.Generic;
using System.Reflection;
using Feature.Battlefield.Script;
using Feature.Card.Script;
using Feature.CardEffect.Script;
using Feature.CombatSystem;
using Feature.Data;
using Feature.GameSessionData;
using Feature.GoogleSheets;
using Feature.Hero;
using Feature.PassiveEffect;
using Feature.PassiveEffect.Script;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

public class DragonbornEffectTests
{
    private GameSessionModel _model;
    private GameData _data;
    private EffectContext _ctx;
    private CardAndHealthEntityOwnerData _caster, _target;
    private readonly List<ScriptableObject> _assets = new();

    [SetUp]
    public void SetUp()
    {
        _model = new GameSessionModel(new GameSessionPlayerData(), new GameSessionPlayerData());
        _model.PlayerHero.MainHeroEntity().HealthValue = _model.EnemyHero.MainHeroEntity().HealthValue = 100;
        _caster = AddMinion(_model.PlayerHero);
        _target = AddMinion(_model.EnemyHero);
        var events = new GameEventDispatcher();
        _data = ScriptableObject.CreateInstance<GameData>();
        _assets.Add(_data);
        var costs = new CalculateCardCostSystem();
        _ctx = new EffectContext
        {
            Caster = _caster, Target = _target, GameSessionModel = _model,
            CombatSystem = new CombatSystem(events, _model, new HealthReactionSystem(new ShieldSystem())),
            CritSystem = new CritSystem(), CardData = Spell(1), EventDispatcher = events,
            CostSystem = costs, UpgradeSystem = new CardUpgradeSystem(costs),
            CardPoolPickSystem = new CardPoolPickSystem(_data)
        };
    }

    [TearDown]
    public void TearDown()
    {
        foreach (var asset in _assets) Object.DestroyImmediate(asset);
        _assets.Clear();
    }

    private static CardAndHealthEntityOwnerData AddMinion(GameSessionPlayerData side)
    {
        var owner = new CardAndHealthEntityOwnerData { HealthValue = 12, MaxHealth = 12 };
        side.CardAndHealthEntityOwners.Add(owner);
        new PassiveEffectsLifecycleSystem(owner, owner.PassiveEffects);
        return owner;
    }

    private SpellCardData Spell(int amount, params CardEffect[] effects)
    {
        var spell = ScriptableObject.CreateInstance<SpellCardData>();
        _assets.Add(spell);
        spell.Values = new List<int> { amount };
        spell.Specialization = new List<AllHeroClass>();
        Set(spell, "_effects", new List<CardEffect>(effects));
        return spell;
    }

    // Поля SerializeReference, которые на реальных картах заполняются через инспектор.
    private static void Set(object obj, string field, object value) =>
        obj.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(obj, value);

    private static void SetModifiers(AddCardsToHandEffect effect, params IGeneratedCardModifier[] modifiers) =>
        typeof(AddCardsToHandEffect).GetField("_modifiers", BindingFlags.NonPublic | BindingFlags.Instance)
            .SetValue(effect, new List<IGeneratedCardModifier>(modifiers));

    private void GuaranteeCrit()
    {
        var buff = new CritChanceBuff();
        buff.AddBonus(100);
        _caster.PassiveEffects.Add(buff);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void CritEffectsUseNestedSlotsAndLeaveTheNextEffectAtItsOwnValue(bool critical)
    {
        if (critical) GuaranteeCrit();
        var trigger = new DealDamageCritTrigger();
        var shared = new AddShieldEffect();
        Set(shared, "TargetSelection", TargetSelectionType.Self);
        Set(shared, "_valueSource", new CardValueSource { Value = CardValueSource.Slot.Value1 });
        Set(trigger, "_onCritEffects", new List<CardEffect> { shared, new AddHealthEffect(), new AddShieldEffect() });
        var following = new AddHealthEffect();
        Set(following, "TargetSelection", TargetSelectionType.Self);
        _ctx.CardData = Spell(1, trigger, following);
        _ctx.CardData.Values.AddRange(new[] { 5, 8, 3 });
        _ctx.CurrentEffectsList = _ctx.CardData.Effects;
        CardEffect.ExecuteAll(_ctx, _ctx.CardData.Effects);
        Assert.AreEqual(critical ? 16 : 11, _target.HealthValue);
        Assert.AreEqual(critical ? 8 : 0, _target.ShieldValue);
        Assert.AreEqual(critical ? 1 : 0, _caster.ShieldValue);
        Assert.AreEqual(15, _caster.HealthValue);
        Assert.AreSame(_ctx.CardData.Effects, _ctx.CurrentEffectsList);
    }

    [Test]
    public void AttackSeriesStillGeneratesAFreeCopyOnCrit()
    {
        GuaranteeCrit();
        _ctx.CardData = AssetDatabase.LoadAssetAtPath<SpellCardData>(
            "Assets/Feature/Card/Resources/Configs/Spells/Warrior/Серия атак.asset");
        _ctx.CurrentEffectsList = _ctx.CardData.Effects;
        CardEffect.ExecuteAll(_ctx, _ctx.CardData.Effects);
        // У сохранённого генератора TargetSelection = Target.
        Assert.AreEqual(1, _target.CountCardsInHand);
        var copy = _target.CardsInHand.CurrentValue[0];
        _assets.Add(copy);
        Assert.AreNotSame(_ctx.CardData, copy);
        Assert.AreEqual(_ctx.CardData.Name, copy.Name);
        Assert.AreEqual(0, copy.Cost);
    }

    [TestCase(CardScalingMode.Single, 5, 1, 0)]
    [TestCase(CardScalingMode.CardCount, 0, 0, 0)]
    [TestCase(CardScalingMode.CardCount, 3, 3, 0)]
    [TestCase(CardScalingMode.CardCount, 9, 6, 0)]
    [TestCase(CardScalingMode.CardLevel, 1, 2, 0)]
    [TestCase(CardScalingMode.CardLevel, 2, 2, 1)]
    [TestCase(CardScalingMode.CardLevel, 5, 2, 2)]
    public void SummonScalesSecondValueAndTargetsEachPlacedCopy(
        CardScalingMode mode, int value, int expectedCount, int upgrades)
    {
        var template = ScriptableObject.CreateInstance<MinionCardData>();
        _assets.Add(template);
        template.Health = 5;
        ((List<CardUpgradeData>)template.Upgrades).Add(new CardUpgradeData
            { Parameter = CardUpgradeType.Health, Limit = 7 });
        var summon = new SummonEffect();
        Set(summon, "filter", new CardPickFilter
            { ClassSource = ClassSource.Manual, SpecificCard = new CardStatsData[] { template } });
        Set(summon, "_scalingSettings", new CardScalingSettings { UpgradeType = mode, Count = 2 });
        Set(summon, "_targetSummoned", true);
        var side = _model.PlayerHero;
        side.InitBoard();
        var board = new BoardManager(_model, null);
        var owners = new List<CardAndHealthEntityOwnerData>();
        board.OnCardAdded += (card, index, player) =>
        {
            _assets.Add(card);
            var owner = AddMinion(player);
            owner.CardId = card.id;
            owner.HealthValue = card.Health;
            owners.Add(owner);
        };
        board.Subscribe(side);
        var field = new GameObject("Summon test");
        try
        {
            _ctx.BattlefieldSystem = field.AddComponent<BattlefieldSystem>();
            Set(_ctx.BattlefieldSystem, "_boardManager", board);
            Set(_ctx.BattlefieldSystem, "_upgradeSystem", _ctx.UpgradeSystem);
            _ctx.CardData = Spell(1, new DamageEffect(), summon, new AddShieldEffect());
            _ctx.CardData.Values.AddRange(new[] { value, 8 });
            _ctx.CurrentEffectsList = _ctx.CardData.Effects;
            CardEffect.ExecuteAll(_ctx, _ctx.CurrentEffectsList);
            Assert.AreEqual(expectedCount, owners.Count);
            foreach (var owner in owners)
            {
                Assert.AreEqual(5 + upgrades, owner.HealthValue);
                Assert.AreEqual(8, owner.ShieldValue);
            }
            Assert.AreSame(_target, _ctx.Target);
            Assert.AreEqual(0, _target.ShieldValue);
            Assert.AreEqual(5, template.Health);
            Assert.AreEqual(0, template.Level);
        }
        finally
        {
            Object.DestroyImmediate(field);
        }
    }

    [TestCase(0, 1, 0)]
    [TestCase(1, 1, 0)]
    [TestCase(2, 1, 1)]
    [TestCase(3, 2, 2)]
    [TestCase(6, 1, 2)]
    public void CardLevelUsesFixedCountAndRollsOnlyAboveLevelOne(int level, int count, int upgrades)
    {
        var template = Spell(3);
        template.BaseCost = 5;
        ((List<CardUpgradeData>)template.Upgrades).Add(new CardUpgradeData { Limit = 5 });
        var generate = new GenerateTemporaryHandCardEffect();
        Set(generate, "filter", new CardPickFilter
        {
            ClassSource = ClassSource.Manual, SpecificCard = new CardStatsData[] { template }
        });
        Set(generate, "_scalingSettings", new CardScalingSettings { UpgradeType = CardScalingMode.CardLevel, Count = count });
        Set(generate, "_valueSource", new CardValueSource { Value = CardValueSource.Slot.Value3 });
        SetModifiers(generate, new ModifyHandCardCostEffect());
        _ctx.CardData.Values = new() { 1, 7, level };
        CardEffect.ExecuteAll(_ctx, new CardEffect[] { generate, new AddShieldEffect() });

        Assert.AreEqual(count, _target.CountCardsInHand);
        foreach (SpellCardData copy in _target.CardsInHand.CurrentValue)
        {
            _assets.Add(copy);
            Assert.AreEqual(upgrades, copy.Level);
            Assert.AreEqual(3 + upgrades, copy.Values[0]);
            Assert.AreEqual(4, copy.Cost);
        }
        Assert.AreEqual(7, _target.ShieldValue);
        Assert.AreEqual(3, template.Values[0]);
    }

    [Test]
    public void CardLevelSkipsDuplicateUpgradeButPreservesDiscountSlot()
    {
        var template = Spell(3);
        template.BaseCost = 5;
        ((List<CardUpgradeData>)template.Upgrades).Add(new CardUpgradeData());
        var generate = new GenerateTemporaryHandCardEffect();
        Set(generate, "filter", new CardPickFilter
        {
            ClassSource = ClassSource.Manual, SpecificCard = new CardStatsData[] { template }
        });
        Set(generate, "_scalingSettings", new CardScalingSettings { UpgradeType = CardScalingMode.CardLevel });
        SetModifiers(generate, new UpgradeCardEffect(), new ModifyHandCardCostEffect());
        _ctx.CardData.Values = new() { 2, 3, 1 };
        generate.Execute(_ctx);
        Assert.AreEqual(1, _target.CountCardsInHand);
        var copy = _target.CardsInHand.CurrentValue[0];
        _assets.Add(copy);
        Assert.AreEqual(1, copy.Level);
        Assert.AreEqual(4, copy.Cost);
    }

    [TestCase(0, 0)]
    [TestCase(1, 1)]
    [TestCase(5, 2)]
    public void GeneratedCopiesRollTheirOwnUpgradesBeforeEnteringHand(int requested, int expected)
    {
        var template = Spell(3);
        template.BaseCost = 5;
        ((List<CardUpgradeData>)template.Upgrades).Add(new CardUpgradeData { Limit = 5 });
        var generate = new GenerateTemporaryHandCardEffect();
        Set(generate, "filter", new CardPickFilter
        {
            ClassSource = ClassSource.Manual, SpecificCard = new CardStatsData[] { template }
        });
        var upgrade = new UpgradeCardEffect();
        Set(upgrade, "_valueSource", new CardValueSource { Value = CardValueSource.Slot.Value3 });
        SetModifiers(generate, upgrade, new ModifyHandCardCostEffect());
        _ctx.CardData.Values = new() { 2, 1, requested };
        _ctx.CardData.Level = 8;
        generate.Execute(_ctx);

        Assert.AreEqual(2, _target.CountCardsInHand);
        foreach (SpellCardData copy in _target.CardsInHand.CurrentValue)
        {
            _assets.Add(copy);
            Assert.AreEqual(expected, copy.Level);
            Assert.AreEqual(3 + expected, copy.Values[0]);
            Assert.AreEqual(4, copy.Cost);
        }
        Assert.AreNotSame(_assets[^1], _assets[^2]);
        Assert.AreEqual(0, template.Level);
        Assert.AreEqual(3, template.Values[0]);
        Assert.IsNull(_ctx.TargetCard);
    }

    [Test]
    public void DrawUpgradesOnlyHandCopyAndConsumesItsValueSlot()
    {
        var original = Spell(3);
        ((List<CardUpgradeData>)original.Upgrades).Add(new CardUpgradeData());
        _caster.SetBaseDeck(new List<CardStatsData> { original });
        _caster.AddCardToDeck(original);
        var draw = new DrawCardsEffect();
        SetModifiers(draw, new UpgradeCardEffect());
        _ctx.CardData.Values = new() { 1, 2, 7 };
        CardEffect.ExecuteAll(_ctx, new CardEffect[] { draw, new AddShieldEffect() });
        var copy = (SpellCardData)_caster.CardsInHand.CurrentValue[0];
        _assets.Add(copy);
        Assert.AreEqual(5, copy.Values[0]);
        Assert.AreEqual(3, original.Values[0]);
        Assert.AreEqual(7, _target.ShieldValue);
    }

    [TestCase(CardValueSource.Slot.Value1)]
    [TestCase(CardValueSource.Slot.Value2)]
    [TestCase(CardValueSource.Slot.Value3)]
    public void CardValueSourceReadsAbsoluteSlot(CardValueSource.Slot slot)
    {
        _ctx.CardData.Values = new() { 2, 4, 6 };
        _ctx.ValueIndex = 5;
        var source = new CardValueSource { Value = slot };
        Assert.AreEqual(_ctx.CardData.Values[(int)slot], source.GetValue(_ctx));
    }

    [Test]
    public void SelfAndTargetShareUpgradedDamageWithoutConsumingTheNextSlot()
    {
        var self = new DamageEffect();
        Set(self, "TargetSelection", TargetSelectionType.Self);
        Set(self, "_valueSource", new CardValueSource { Value = CardValueSource.Slot.Value1 });
        var spell = Spell(3, new DamageEffect(), self, new AddShieldEffect());
        spell.Values.Add(7);
        _ctx.CardData = Object.Instantiate(spell);
        _assets.Add(_ctx.CardData);
        new CardUpgradeSystem(new CalculateCardCostSystem()).Apply(_ctx.CardData,
            new[] { new CardUpgradeResult(CardUpgradeType.Value1, 5, -1) });
        CardEffect.ExecuteAll(_ctx, _ctx.CardData.Effects);
        Assert.AreEqual(7, _caster.HealthValue);
        Assert.AreEqual(7, _target.HealthValue);
        Assert.AreEqual(7, _target.ShieldValue);
        Assert.AreEqual(3, spell.Values[0]);
    }

    [Test]
    public void ShieldReactsOnlyToHealthLossAndCanTriggerAgain()
    {
        var effect = new AddShieldEffect();
        Set(effect, "TargetSelection", TargetSelectionType.Self);
        var passive = new OnDamageTakenPassive();
        Set(passive, "_effect", effect);
        var grant = new AddPassiveEffect();
        Set(grant, "_passiveTemplate", passive);
        var spell = Spell(1, grant);
        Set(spell, "_applyOnSummon", true);
        _caster.SpellsList = new List<SpellCardData> { spell };
        new DeckFillSystem(_data).InitializeDeck(_caster);
        Assert.IsEmpty(_caster.BaseDeck);
        new CardCastService(_model, null, _ctx.CombatSystem, _ctx.CardPoolPickSystem, _ctx.EventDispatcher,
            null, _ctx.CritSystem, _ctx.CostSystem, _ctx.UpgradeSystem).ApplySummonPassives(_caster);

        _ctx.CombatSystem.DealDamage(_caster, 3, _target);
        Assert.AreEqual(1, _caster.ShieldValue);
        _ctx.CombatSystem.DealDamage(_caster, 1, _target);
        Assert.AreEqual(0, _caster.ShieldValue);
        _ctx.CombatSystem.DealDamage(_caster, 2, _target);
        Assert.AreEqual(1, _caster.ShieldValue);
        Assert.AreEqual(7, _caster.HealthValue);
        _ctx.CombatSystem.DealDamage(_caster, 100, _target);
        Assert.AreEqual(0, _caster.ShieldValue);
    }

    [Test]
    public void PureDamageBypassesArmorAndShieldUntilRemoved()
    {
        var passive = new PureDamagePassive();
        _caster.PassiveEffects.Add(passive);
        _target.SetShield(2);
        _target.ArmorValue = 3;
        _ctx.CombatSystem.DealDamage(_target, 4, _caster);
        Assert.AreEqual(8, _target.HealthValue);
        Assert.AreEqual(2, _target.ShieldValue);
        Assert.AreEqual(3, _target.ArmorValue);
        _caster.PassiveEffects.Remove(passive);
        _ctx.CombatSystem.DealDamage(_target, 4, _caster);
        Assert.AreEqual(8, _target.HealthValue);
        Assert.AreEqual(1, _target.ArmorValue);
    }

    [Test]
    public void RamCountsSelfAndHeroesButExcludesBlockedDamage()
    {
        _target.ArmorValue = 1;
        new DamageAndGainHealthEffect().Execute(_ctx);
        Assert.AreEqual(15, _caster.MaxHealth);
        Assert.AreEqual(14, _caster.HealthValue);
        Assert.AreEqual(12, _target.HealthValue);
    }

    [Test]
    public void CriticalShieldCapsOverkillAndProtectsCaster()
    {
        _target.HealthValue = 2;
        _ctx.CardData = Spell(8);
        new DealDamageEquipShieldEffect().Execute(_ctx);
        Assert.AreEqual(2, _caster.ShieldValue);
        Assert.AreEqual(0, _target.ShieldValue);
    }

    [Test]
    public void FlameRecalculatesWavesAndCleansUpTemporaryBurning()
    {
        _target.HealthValue = 5;
        var flame = new DragonFlameEffect();
        _ctx.CardData = Spell(1, flame);
        flame.Execute(_ctx);
        Assert.AreEqual(0, _target.HealthValue);
        Assert.AreEqual(95, _model.EnemyHero.MainHeroEntity().HealthValue);
        Assert.AreEqual(12, _caster.HealthValue);
        Assert.IsEmpty(_caster.PassiveEffects.ActivePassives.CurrentValue);
    }

    [Test]
    public void FlamePreservesPreviousWatcherAndBonus()
    {
        var watcher = new FireDamageBonusWatcher();
        watcher.AddBonus(2);
        var bonus = new FireDamageBonus();
        bonus.AddBonus(3);
        _caster.PassiveEffects.Add(watcher);
        _caster.PassiveEffects.Add(bonus);
        var flame = new DragonFlameEffect();
        _ctx.CardData = Spell(1, flame);
        flame.Execute(_ctx);
        Assert.AreEqual(0, _target.HealthValue);
        Assert.AreSame(watcher, _caster.PassiveEffects.Find<FireDamageBonusWatcher>());
        Assert.AreSame(bonus, _caster.PassiveEffects.Find<FireDamageBonus>());
        Assert.AreEqual(3, bonus.Value.CurrentValue);
        Assert.AreEqual(2, watcher.Value.CurrentValue);
    }

    [Test]
    public void PurgeUsesSourceClassRarityAndSpecificCards()
    {
        var a = Spell(1);
        a.Name = "A";
        a.Specialization.Add(AllHeroClass.Warrior);
        a.Rarity = CardRarity.Hidden;
        var b = Spell(1);
        b.Name = "B";
        b.Specialization.Add(AllHeroClass.Warrior);
        b.Rarity = CardRarity.Common;
        _target.PassiveEffects.Add(new PureDamagePassive { SourceCard = a });
        _target.PassiveEffects.Add(new ImmortalPassive { SourceCard = b });
        _target.PassiveEffects.Add(new CritChanceBuff());
        var filter = new CardPickFilter
        {
            ClassSource = ClassSource.Manual, ManualClass = AllHeroClass.Warrior,
            RaritySource = RaritySource.Manual, ManualRarities = new List<CardRarity> { CardRarity.Hidden }
        };
        var purge = new PurgeEffect();
        Set(purge, "_sourceFilter", filter);
        purge.Execute(_ctx);
        Assert.IsNull(_target.PassiveEffects.Find<PureDamagePassive>());
        Assert.IsNotNull(_target.PassiveEffects.Find<ImmortalPassive>());
        filter.SpecificCard = new CardStatsData[] { a, b };
        purge.Execute(_ctx);
        Assert.AreEqual(1, _target.PassiveEffects.ActivePassives.CurrentValue.Count);
    }

    [Test]
    public void ReactionMayDamageSelfWithoutRecursing()
    {
        var damage = new DamageEffect();
        Set(damage, "TargetSelection", TargetSelectionType.Self);
        var reaction = new OnDamageTakenPassive();
        Set(reaction, "_effect", damage);
        reaction.OnAppliedFromCard(_ctx);
        _caster.PassiveEffects.Add(reaction);
        var hit = _ctx.CombatSystem.DealDamageAndMeasure(_caster, 3, _target);
        Assert.AreEqual(3, hit.LostHealth);
        Assert.AreEqual(8, _caster.HealthValue);
    }

    [Test]
    public void RamDoesNotResurrectCaster()
    {
        _caster.HealthValue = 1;
        new DamageAndGainHealthEffect().Execute(_ctx);
        Assert.AreEqual(0, _caster.HealthValue);
        Assert.AreEqual(12, _caster.MaxHealth);
    }

    [Test]
    public void BlockedHitDoesNotReplaceShield()
    {
        _target.SetShield(3);
        _caster.SetShield(5);
        new DealDamageEquipShieldEffect().Execute(_ctx);
        Assert.AreEqual(5, _caster.ShieldValue);
        Assert.AreEqual(2, _target.ShieldValue);
    }

    [Test]
    public void ObsidianDefenseBurnsAndBlocksDamageUntilTurnEnd()
    {
        var template = AssetDatabase.LoadAssetAtPath<SpellCardData>(
            "Assets/Feature/Card/Resources/Configs/Spells/Vulcan Imperator/Обсидиановая защита.asset");
        Assert.IsNotNull(template);
        var spell = Object.Instantiate(template);
        _assets.Add(spell);
        spell.SourceId = spell.id;
        _caster.SetBaseDeck(new List<CardStatsData> { spell });
        _caster.Chakra = spell.Cost;
        _caster.SetShield(1);
        _caster.ArmorValue = 2;

        new CardCastService(_model, null, _ctx.CombatSystem, _ctx.CardPoolPickSystem, _ctx.EventDispatcher,
            null, _ctx.CritSystem, _ctx.CostSystem, _ctx.UpgradeSystem).Cast(spell, _caster, null);

        Assert.IsEmpty(_caster.BaseDeck);
        Assert.IsNotNull(_caster.PassiveEffects.Find<DamageImmunityPassive>());
        foreach (var type in new[] { DamageType.Normal, DamageType.Pure, DamageType.Deadly })
        {
            var hit = _ctx.CombatSystem.DealDamageAndMeasure(_caster, 5, _target, type: type);
            Assert.AreEqual(0, hit.LostHealth, type.ToString());
            Assert.IsFalse(hit.Lethal, type.ToString());
        }
        Assert.AreEqual(12, _caster.HealthValue);
        Assert.AreEqual(1, _caster.ShieldValue);
        Assert.AreEqual(2, _caster.ArmorValue);

        _caster.PassiveEffects.CleanupExpiredPassives();
        Assert.IsNull(_caster.PassiveEffects.Find<DamageImmunityPassive>());
        Assert.AreEqual(5, _ctx.CombatSystem.DealDamageAndMeasure(_caster, 5, _target, type: DamageType.Pure).LostHealth);
    }

    [TestCase(0, 12)]
    [TestCase(1, 9)]
    [TestCase(2, 6)]
    public void ShieldStrikeRepeatsSingleDamageValueForEachShieldPoint(int shield, int expectedHealth)
    {
        var spell = AssetDatabase.LoadAssetAtPath<SpellCardData>(
            "Assets/Feature/Card/Resources/Configs/Spells/Molten Ironclad/Удар щита.asset");
        Assert.IsNotNull(spell);
        Assert.That(spell.Values, Is.EqualTo(new[] { 3 }));
        _caster.Chakra = spell.Cost;
        _caster.SetShield(shield);

        new CardCastService(_model, null, _ctx.CombatSystem, _ctx.CardPoolPickSystem, _ctx.EventDispatcher,
            null, _ctx.CritSystem, _ctx.CostSystem, _ctx.UpgradeSystem).Cast(spell, _caster, _target);

        Assert.AreEqual(expectedHealth, _target.HealthValue);
    }

    [Test]
    public void MissingDamageValueInRepeatWarnsAndDoesNotInterruptCast()
    {
        _ctx.CardData = Spell(1, new RepeatEffect(), new DamageEffect());
        _ctx.CardData.Name = "Missing damage value";
        _ctx.CurrentEffectsList = _ctx.CardData.Effects;
        LogAssert.Expect(LogType.Warning, "[CardEffect] Card 'Missing damage value' has no Values[1]. Using 0.");

        CardEffect.ExecuteAll(_ctx, _ctx.CardData.Effects);

        Assert.AreEqual(12, _target.HealthValue);
    }

    [Test]
    public void FlameStopsEvenIfEveryTargetIsImmortal()
    {
        foreach (var owner in _model.GetAllEntityOwners())
        {
            owner.HealthValue = 1;
            owner.PassiveEffects.Add(new ImmortalPassive());
        }
        var flame = new DragonFlameEffect();
        _ctx.CardData = Spell(1, flame);
        flame.Execute(_ctx);
        Assert.AreEqual(1, _target.HealthValue);
        Assert.IsNull(_caster.PassiveEffects.Find<FireDamageBonus>());
        Assert.IsNull(_caster.PassiveEffects.Find<FireDamageBonusWatcher>());
    }

    [TestCase(CardScalingMode.Single, 3, 1, 1)]
    [TestCase(CardScalingMode.CardCount, 0, 0, 0)]
    [TestCase(CardScalingMode.CardCount, 3, 3, 3)]
    [TestCase(CardScalingMode.CardLevel, 0, 2, 2)]
    [TestCase(CardScalingMode.CardLevel, 1, 2, 2)]
    [TestCase(CardScalingMode.CardLevel, 3, 2, 6)]
    [TestCase(CardScalingMode.CardLevel, 8, 2, 6)]
    public void CastScalingUpgradesEachCopyBeforeResolvingDamage(
        CardScalingMode mode, int value, int expectedCasts, int expectedDamage)
    {
        var attack = Spell(1, new DamageEffect());
        attack.TargetType = TargetType.AnyTarget;
        ((List<CardUpgradeData>)attack.Upgrades).Add(new CardUpgradeData { Limit = 3 });
        var cast = new CastCardsEffect();
        Set(cast, "filter", new CardPickFilter
            { ClassSource = ClassSource.Manual, SpecificCard = new CardStatsData[] { attack } });
        Set(cast, "_scalingSettings", new CardScalingSettings { UpgradeType = mode, Count = 2 });
        Set(cast, "_valueSource", new CardValueSource { Value = CardValueSource.Slot.Value2 });
        _ctx.CardData.Values = new() { 7, value };
        var copies = new HashSet<CardStatsData>();
        _ctx.EventDispatcher.Subscribe<DamageDealtInfo>(info =>
        {
            if (copies.Add(info.SourceCard)) _assets.Add(info.SourceCard);
        });
        cast.Execute(_ctx);
        Assert.AreEqual(expectedCasts, copies.Count);
        Assert.AreEqual(12 - expectedDamage, _target.HealthValue);
        Assert.AreEqual(1, attack.Values[0]);
        Assert.AreEqual(0, attack.Level);
    }

    [Test]
    public void EruptionCastsOneWarriorAttackPerBonus()
    {
        var attack = Spell(1, new DamageEffect());
        attack.TargetType = TargetType.AnyTarget;
        attack.Specialization.Add(AllHeroClass.Warrior);
        _data.warriorCards.Add(attack);
        var template = AssetDatabase.LoadAssetAtPath<SpellCardData>(
            "Assets/Feature/Card/Resources/Configs/Spells/Vulcan Imperator/Извержение клинков.asset");
        _ctx.CardData = Object.Instantiate(template);
        _assets.Add(_ctx.CardData);
        var cast = (CastCardsEffect)_ctx.CardData.Effects[0];
        Set(cast, "TargetSelection", TargetSelectionType.Target);
        _ctx.EventDispatcher.Subscribe<DamageDealtInfo>(info =>
        {
            if (info.SourceCard != null && !_assets.Contains(info.SourceCard))
                _assets.Add(info.SourceCard);
        });
        cast.Execute(_ctx);
        Assert.AreEqual(12, _target.HealthValue);
        var bonus = new FireDamageBonus();
        bonus.AddBonus(3);
        _caster.PassiveEffects.Add(bonus);
        cast.Execute(_ctx);
        Assert.AreEqual(9, _target.HealthValue);
        Assert.AreEqual(3, bonus.Value.CurrentValue);
    }
}
