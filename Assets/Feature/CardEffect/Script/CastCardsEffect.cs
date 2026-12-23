using System;
using System.Collections.Generic;
using Feature.Card.Script;
using Feature.GameSessionData;
using Feature.GoogleSheets;
using UnityEngine;
using UnityEngine.Serialization;

namespace Feature.CardEffect.Script
{
    /// <summary>
    /// Кастует случайную карту по фильтру. Пул целей задаётся через TargetSelection
    /// (как у обычных эффектов), но тут он определяет, куда упадёт КАРТА.
    /// Карты без цели (All / BoardPlace) кастуются как обычно.
    /// </summary>
    [Serializable]
    public class CastCardsEffect : CardEffect
    {
        [SerializeField] private CardScalingSettings _scalingSettings = new();
        [FormerlySerializedAs("_query")] [SerializeField] private CardPickFilter filter = new();
        private const int MaxCastDepth = 16;

        public override void Execute(EffectContext ctx)
        {
            if (ctx.CastDepth >= MaxCastDepth) return;
            var (count, upgrades) = ResolveScaling(ctx, _scalingSettings);
            for (int i = 0; i < count && ctx.Caster.HealthValue > 0; i++)
                CastOne(ctx, upgrades);
        }

        private void CastOne(EffectContext ctx, int upgrades)
        {
            var card = ctx.CardPoolPickSystem.PickInstance(filter, ctx);
            if (card == null) return;

            if (card is SpellCardData spell)
            {
                var target = PickRandomTarget(spell, ctx);
                if (target == null && spell.TargetType != TargetType.All && spell.TargetType != TargetType.BoardPlace)
                    return;
                if (upgrades > 0) ctx.UpgradeSystem.ApplyRandom(spell, upgrades);
                CastSpell(spell, ctx, target);
            }
            else if (card is MinionCardData)
            {
                var playerData = ctx.GameSessionModel.GetPlayerDataByOwner(ctx.Caster);
                if (playerData == null) return;
                if (upgrades > 0) ctx.UpgradeSystem.ApplyRandom(card, upgrades);
                ctx.BattlefieldSystem.AddCardInBattlefield(playerData, card);
            }
        }

        private CardAndHealthEntityOwnerData PickRandomTarget(SpellCardData spell, EffectContext ctx)
        {
            // Карты, которым цель не нужна, кастуются без цели.
            if (spell.TargetType == TargetType.All || spell.TargetType == TargetType.BoardPlace)
                return null;

            var pool = GetTargetsPool(ctx);
            pool.RemoveAll(t => t == null || t.HealthValue <= 0 ||
                (spell.TargetCheck != null && !spell.TargetCheck.CanPick(t, ctx.Caster, ctx.GameSessionModel)) ||
                (spell.TargetType == TargetType.OtherTarget && t == ctx.Caster) ||
                (spell.TargetType == TargetType.AllyTarget && !ctx.GameSessionModel.AreAllies(t, ctx.Caster)) ||
                (spell.TargetType == TargetType.EnemyTarget && ctx.GameSessionModel.AreAllies(t, ctx.Caster)));
            return pool.Count == 0 ? null : pool[UnityEngine.Random.Range(0, pool.Count)];
        }

        private static void CastSpell(SpellCardData spell, EffectContext ctx, CardAndHealthEntityOwnerData target)
        {
            var castContext = new EffectContext
            {
                CastDepth = ctx.CastDepth + 1,
                Caster = ctx.Caster,
                Target = target,
                GameSessionModel = ctx.GameSessionModel,
                BattlefieldSystem = ctx.BattlefieldSystem,
                CombatSystem = ctx.CombatSystem,
                CardData = spell,
                CurrentEffectsList = spell.Effects,
                CardPoolPickSystem = ctx.CardPoolPickSystem,
                TurnEffectQueue = ctx.TurnEffectQueue,
                CritSystem = ctx.CritSystem,
                CostSystem = ctx.CostSystem,
                UpgradeSystem = ctx.UpgradeSystem,
                EventDispatcher = ctx.EventDispatcher,
            };

            int hpBefore = target != null ? target.HealthValue : 0;
            int armorBefore = target != null ? target.ArmorValue : 0;

            Debug.Log($"[CastCards] ═══════════════════════════");
            Debug.Log($"[CastCards] Card   : {spell.Name} (Cost={spell.Cost})");
            Debug.Log($"[CastCards] Caster : {DescribeOwner(ctx.Caster, ctx)}");
            Debug.Log($"[CastCards] Target : {DescribeOwner(target, ctx)} | HP={hpBefore} | Armor={armorBefore}");
            LogEffects(spell, castContext);

            CardEffect.ExecuteAll(castContext, spell.Effects);

            int hpAfter = target != null ? target.HealthValue : 0;
            int armorAfter = target != null ? target.ArmorValue : 0;

            Debug.Log($"[CastCards] Result : {DescribeOwner(target, ctx)} | HP={hpAfter} ({(hpAfter - hpBefore >= 0 ? "+" : "")}{hpAfter - hpBefore}) | Armor={armorAfter} ({(armorAfter - armorBefore >= 0 ? "+" : "")}{armorAfter - armorBefore})");
            Debug.Log($"[CastCards] ═══════════════════════════");
        }

        private static string DescribeOwner(CardAndHealthEntityOwnerData owner, EffectContext ctx)
        {
            if (owner == null) return "null";

            var playerData = ctx.GameSessionModel.GetPlayerDataByOwner(owner);
            bool isHero = playerData != null && owner == playerData.MainHeroEntity();

            if (isHero)
                return $"Hero({owner._heroName})";

            return $"Minion({owner.CardId})";
        }

        private static void LogEffects(SpellCardData spell, EffectContext castContext)
        {
            if (spell.Effects == null) return;

            Debug.Log($"[CastCards] Effects: {spell.Effects.Count}");

            for (int i = 0; i < spell.Effects.Count; i++)
            {
                var effect = spell.Effects[i];

                if (effect == null)
                {
                    Debug.Log($"[CastCards]   [{i}] null");
                    continue;
                }

                var targets = effect.GetTargetsPool(castContext);

                Debug.Log($"[CastCards]   [{i}] {effect.GetType().Name} target={DescribeTargets(targets, castContext)}");
            }
        }

        private static string DescribeTargets(List<CardAndHealthEntityOwnerData> targets, EffectContext ctx)
        {
            if (targets == null || targets.Count == 0) return "none";

            var names = new List<string>(targets.Count);

            foreach (var target in targets)
                names.Add(DescribeOwner(target, ctx));

            return string.Join(", ", names);
        }
    }
}
