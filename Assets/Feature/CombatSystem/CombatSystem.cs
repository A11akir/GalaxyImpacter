using Feature.GameSessionData;
using Feature.PassiveEffect;
using Feature.PassiveEffect.Script;

namespace Feature.CombatSystem
{
    public class CombatSystem
    {
        private readonly GameSessionModel _gameSessionModel;
        private readonly GameEventDispatcher _eventDispatcher;
        private readonly HealthReactionSystem _healthReactionSystem;

        public CombatSystem(GameEventDispatcher eventDispatcher, GameSessionModel gameSessionModel, HealthReactionSystem healthReactionSystem)
        {
            _eventDispatcher = eventDispatcher;
            _gameSessionModel = gameSessionModel;
            _healthReactionSystem = healthReactionSystem;
        }

        /// <summary>
        /// Наносит урон. Возвращает true, если именно этот урон убил цель.
        /// </summary>
        public bool DealDamage(
            CardAndHealthEntityOwnerData target,
            int damage,
            CardAndHealthEntityOwnerData source,
            CardStatsData sourceCard = null,
            DamageType type = DamageType.Normal) =>
            DealDamageAndMeasure(target, damage, source, sourceCard, type).Lethal;

        // Потеря HP именно от этого удара, без избыточного урона и вложенных атак.
        public (int LostHealth, bool Lethal) DealDamageAndMeasure(
            CardAndHealthEntityOwnerData target, int damage, CardAndHealthEntityOwnerData source,
            CardStatsData sourceCard = null, DamageType type = DamageType.Normal)
        {
            if (target == null || target.HealthValue <= 0 || damage <= 0) return default;

            if (source?.PassiveEffects.Find<PureDamagePassive>() != null)
                type = DamageType.Pure;

            var result = _healthReactionSystem.ApplyDamage(target, damage, type, IsHero(target), source);
            if (result.LostHealth > 0 && !result.Lethal && target.HealthValue > 0)
                _eventDispatcher.Notify(target, new DamageTakenInfo(target, source, result.LostHealth));

            var info = new DamageDealtInfo
            {
                Source = source, Target = target, SourceCard = sourceCard, Amount = damage, Type = type
            };
            if (source != null) _eventDispatcher.Notify(source, info);

            return result;
        }

        /// <summary>Восстанавливает HP цели с учётом запретов на лечение. Возвращает сколько реально вылечено.</summary>
        public int Heal(CardAndHealthEntityOwnerData target, int heal) =>
            _healthReactionSystem.ApplyHeal(target, heal);

        private bool IsHero(CardAndHealthEntityOwnerData target)
        {
            var playerData = _gameSessionModel.GetPlayerDataByOwner(target);
            return playerData != null && target == playerData.MainHeroEntity();
        }
    }
}
