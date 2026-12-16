using System;
using System.Collections.Generic;
using System.Linq;
using Feature.GameSessionData;
using Feature.PassiveEffect.Script;
using UnityEngine;

namespace Feature.CardEffect.Script
{
    /// <summary>
    /// Повторяет следующие эффекты, пока цель жива. Цель берётся из TargetSelection
    /// этого контейнера (Self / Target / Enemies и т.д.).
    /// </summary>
    [Serializable]
    public class RepeatWhileAliveEffect : CardEffect
    {
        // Сколько следующих эффектов карты повторяется.
        [SerializeField] private int _affectedCount = 1;

        // Страховка от вечного цикла: если эффект не уменьшает здоровье.
        [SerializeField] private int _maxRepeats = 100;

        public override int ControlledFollowingCount => Mathf.Max(0, _affectedCount);

        public override void Execute(EffectContext context)
        {
            var targets = GetTargetsPool(context);
            if (targets.Count == 0) return;

            // Неуязвимость не даст цели умереть — повторяем не больше, чем у неё здоровья.
            int repeatLimit = HasInvulnerability(targets)
                ? targets.Max(target => target != null ? target.HealthValue : 0)
                : _maxRepeats;

            for (int i = 0; i < repeatLimit; i++)
            {
                bool anyAlive = targets.Any(target => target != null && target.HealthValue > 0);
                if (!anyAlive) break;

                ExecuteFollowingEffects(context, _affectedCount);
            }
        }

        /// <summary>Один из видов неуязвимости не даст цели умереть от эффекта.</summary>
        private static bool HasInvulnerability(List<CardAndHealthEntityOwnerData> targets) =>
            targets.Any(target => target != null && target.PassiveEffects.ActivePassives.CurrentValue
                .Any(passive => passive is IInvulnerable));
    }
}
