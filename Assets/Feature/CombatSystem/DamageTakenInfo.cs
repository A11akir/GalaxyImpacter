using Feature.GameSessionData;

namespace Feature.CombatSystem
{
    public readonly struct DamageTakenInfo
    {
        public readonly CardAndHealthEntityOwnerData Target;
        public readonly CardAndHealthEntityOwnerData Source;
        public readonly int Amount;

        public DamageTakenInfo(CardAndHealthEntityOwnerData target, CardAndHealthEntityOwnerData source, int amount)
        {
            Target = target;
            Source = source;
            Amount = amount;
        }
    }
}
