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

        public bool ApplyDamage(CardAndHealthEntityOwnerData target, int damage, DamageType type, bool targetIsHero, CardAndHealthEntityOwnerData source)
        {
            // Свои атаки: щит полностью гасит урон и не тратит прочность,
            // если у цели SelfInvincibleShieldPassive.
            bool selfHit = source == target;
            bool shieldImmune = selfHit && target.PassiveEffects.ActivePassives.CurrentValue
                .Any(passive => passive is SelfInvincibleShieldPassive);

            int afterShield = shieldImmune ? 0 : _shieldSystem.TryBlock(target, damage, type);

            int finalDamage = CalculateFinalDamage(target, afterShield, type, targetIsHero);

            var reactions = target.PassiveEffects.ActivePassives.CurrentValue
                .OfType<IDamageReaction>()
                .OrderBy(r => r.Priority);

            foreach (var reaction in reactions)
            {
                if (reaction.ReactToDamage(target, ref finalDamage, source))
                    return false;   // урон заблокирован реакцией — смерть не наступила
            }

            target.HealthValue -= finalDamage;
            return target.HealthValue <= 0;   // наступила ли смерть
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

        private int CalculateFinalDamage(CardAndHealthEntityOwnerData target, int damage, DamageType type, bool targetIsHero)
        {
            switch (type)
            {
                case DamageType.Pure:
                    return damage;

                case DamageType.Deadly:
                    if (!targetIsHero && damage > 0)
                    {
                        target.HealthValue = 0;
                        return 0;
                    }
                    return ApplyArmor(target, damage);

                case DamageType.Normal:
                default:
                    return ApplyArmor(target, damage);
            }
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
