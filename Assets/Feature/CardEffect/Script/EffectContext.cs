using System.Collections.Generic;
using Feature.Battlefield.Script;
using Feature.Card.Script;
using Feature.GameSessionData;
using Feature.GoogleSheets;
using Feature.PassiveEffect;
using Feature.PassiveEffect.Script;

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
        public int ValueIndex;
        public int CastDepth;

        /// <summary>Урон, который сейчас применяется (заполняет DamageTriggerPassive).</summary>
        public int Damage;

        public int Value(int offset = 0) => CardData.Values[ValueIndex + offset];

        public CardPoolPickSystem CardPoolPickSystem { get; set; }
        public List<CardEffect> CurrentEffectsList { get; set; }
        
        public HashSet<CardAndHealthEntityOwnerData> UsedTargets { get; set; }

        public TurnTriggerEffectQueue TurnEffectQueue;

        public CritSystem CritSystem;

        public CalculateCardCostSystem CostSystem;

        public GameEventDispatcher EventDispatcher;
    }
}
