using System.Linq;
using Feature.GameSessionData;
using Feature.PassiveEffect.Script;
using UnityEngine;

namespace Feature.CombatSystem
{
    public class HealthReactionSystem
    {
        private readonly ShieldSystem _shieldSystem;

        public HealthReactionSystem(ShieldSystem shieldSystem)
        {
            _shieldSystem = shieldSystem;
        }

        public (int LostHealth, bool Lethal) ApplyDamage(CardAndHealthEntityOwnerData target, int damage, DamageType type, bool targetIsHero, CardAndHealthEntityOwnerData source)
        {
            if (target.PassiveEffects.Find<DamageImmunityPassive>() != null)
                return default;

            // Свои атаки: щит полностью гасит урон и не тратит прочность,
            // если у цели SelfInvincibleShieldPassive.
            bool selfHit = source == target;
            bool shieldImmune = selfHit && target.PassiveEffects.ActivePassives.CurrentValue
                .Any(passive => passive is SelfInvincibleShieldPassive);

            int afterShield = shieldImmune ? 0 : _shieldSystem.TryBlock(target, damage, type);

            if (type == DamageType.Deadly && !targetIsHero && afterShield > 0)
                return LoseHealth(target, target.HealthValue, source);

            int finalDamage = type == DamageType.Pure ? afterShield : ApplyArmor(target, afterShield);

            var reactions = target.PassiveEffects.ActivePassives.CurrentValue
                .OfType<IDamageReaction>()
                .OrderBy(r => r.Priority);

            foreach (var reaction in reactions)
            {
                if (reaction.ReactToDamage(target, ref finalDamage, source))
                    return default;
            }

            return LoseHealth(target, finalDamage, source);
        }

        /// <summary>Восстанавливает HP с учётом запретов. Возвращает сколько реально вылечено.</summary>
        public int ApplyHeal(CardAndHealthEntityOwnerData target, int heal)
        {
            if (target == null || heal <= 0) return 0;

            var reactions = target.PassiveEffects.ActivePassives.CurrentValue
                .OfType<IHealReaction>()
                .OrderBy(r => r.Priority);

            foreach (var reaction in reactions)
                if (!reaction.CanHeal(target, heal))
                    return 0;   // лечение запрещено

            int healthBefore = target.HealthValue;
            int max = target.MaxHealth;

            target.HealthValue = max > 0
                ? Mathf.Min(healthBefore + heal, max)
                : healthBefore + heal;

            return target.HealthValue - healthBefore;
        }

        private static (int LostHealth, bool Lethal) LoseHealth(
            CardAndHealthEntityOwnerData target, int damage, CardAndHealthEntityOwnerData source)
        {
            int before = target.HealthValue;
            if (damage <= 0 || before <= 0) return default;

            // Подписчики Health синхронно обрабатывают смерть.
            target.LastDamageSource = source;
            int lost = System.Math.Min(before, damage);
            target.HealthValue = before - lost;
            return (lost, lost == before);
        }

        private int ApplyArmor(CardAndHealthEntityOwnerData target, int damage)
        {
            int damageLeft = damage;

            if (target.ArmorValue > 0)
            {
                int absorbed = Mathf.Min(target.ArmorValue, damageLeft);
                target.ArmorValue -= absorbed;
                damageLeft -= absorbed;
            }

            return damageLeft;
        }
    }
}
