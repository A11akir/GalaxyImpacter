using System.Collections.Generic;
using Feature.Battlefield.Script;
using Feature.Card.Script;
using Feature.GameSessionData;
using Feature.GoogleSheets;
using Feature.PassiveEffect;
using Feature.PassiveEffect.Script;
using UnityEngine;

namespace Feature.CardEffect.Script
{
    public class EffectContext
    {
        public CardAndHealthEntityOwnerData Caster;

        public GameSessionPlayerData CasterSide;
        public int CasterSlot = -1;
        public CardAndHealthEntityOwnerData Target;
        public List<CardAndHealthEntityOwnerData> Targets;
        public GameSessionModel GameSessionModel;
        public BattlefieldSystem BattlefieldSystem;
        public CombatSystem.CombatSystem CombatSystem;
        public SpellCardData CardData;
        public CardStatsData TargetCard;
        public int EffectIndex;
        public int ValueIndex;
        public int CastDepth;

        /// <summary>Урон, который сейчас применяется (заполняет DamageTriggerPassive).</summary>
        public int Damage;

        public int Value(int offset = 0) => CardData.Values[ValueIndex + offset];

        public int ValueAtOrDefault(int index)
        {
            var values = CardData?.Values;
            if (values != null && index >= 0 && index < values.Count)
                return values[index];

            Debug.LogWarning($"[CardEffect] Card '{CardData?.Name}' has no Values[{index}]. Using 0.", CardData);
            return 0;
        }

        public CardPoolPickSystem CardPoolPickSystem { get; set; }
        public List<CardEffect> CurrentEffectsList { get; set; }
        
        public HashSet<CardAndHealthEntityOwnerData> UsedTargets { get; set; }

        public TurnTriggerEffectQueue TurnEffectQueue;

        public CritSystem CritSystem;

        public CalculateCardCostSystem CostSystem;
        public CardUpgradeSystem UpgradeSystem;

        public GameEventDispatcher EventDispatcher;
    }
}
