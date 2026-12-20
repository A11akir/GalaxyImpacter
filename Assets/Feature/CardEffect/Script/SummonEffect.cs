using System;
using Feature.GoogleSheets;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Feature.CardEffect.Script
{
    /// <summary>
    /// Призывает существо на поле. Кого призвать — задаётся фильтром,
    /// как у GenerateTemporaryHandCardEffect: конкретная карта, класс, редкость и т.д.
    /// Галочка Target Summoned — следующий эффект получает целью заспавненное существо
    /// (у него должен быть TargetSelection = Target).
    /// </summary>
    [Serializable]
    public class SummonEffect : CardEffect
    {
        public enum UpgradeType
        {
            Single = 0,
            MinionCount = 1,
            MinionLevel = 2
        }

        [SerializeField, Tooltip("Single — одно существо без улучшений. Minion Count — Value задаёт количество. Minion Level — Value задаёт уровень: 1 — базовое существо, 2 — одно улучшение.")]
        private UpgradeType _upgradeType;

        [SerializeField, ShowIf(nameof(_upgradeType), UpgradeType.MinionLevel), Min(1)]
        private int _minionCount = 1;

        [SerializeField] private CardPickFilter filter = new();
        [SerializeField] private bool _targetSummoned;

        public override int ControlledFollowingCount => _targetSummoned ? 1 : 0;

        public override void Execute(EffectContext context)
        {
            var playerData = context.CasterSide ?? context.GameSessionModel.GetPlayerDataByOwner(context.Caster);
            if (playerData == null) return;

            int count = 1;
            int upgrades = 0;
            if (_upgradeType == UpgradeType.MinionCount)
                count = GetValue(context);
            else if (_upgradeType == UpgradeType.MinionLevel)
            {
                count = Mathf.Max(1, _minionCount);
                int level = GetValue(context);
                if (level > 1) upgrades = level - 1;
            }

            for (int i = 0; i < count; i++)
            {
                var minion = context.CardPoolPickSystem.Pick(filter, context) as MinionCardData;
                if (minion == null) break;

                var spawned = context.BattlefieldSystem.SummonMinion(playerData, minion, context.CasterSlot, upgrades);
                if (spawned == null) break;
                if (!_targetSummoned) continue;

                var savedTarget = context.Target;
                try
                {
                    context.Target = spawned;
                    ExecuteFollowingEffects(context, ControlledFollowingCount);
                }
                finally
                {
                    context.Target = savedTarget;
                }
            }
        }
    }
}
