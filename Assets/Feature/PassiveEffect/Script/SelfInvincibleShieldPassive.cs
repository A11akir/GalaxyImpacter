using System;
using Feature.GameSessionData;
using R3;

namespace Feature.PassiveEffect.Script
{
    /// <summary>
    /// Щит неуязвим для своих атак: самоурон не тратит прочность щита.
    /// Эффект снимается сам, когда прочность щита падает до 0.
    /// </summary>
    [Serializable]
    public class SelfInvincibleShieldPassive : PassiveEffectBase
    {
        private readonly CompositeDisposable _disposables = new();

        public override void Register(CardAndHealthEntityOwnerData owner)
        {
            owner.Shield
                .Subscribe(value =>
                {
                    if (value <= 0)
                        owner.PassiveEffects.Remove(this);
                })
                .AddTo(_disposables);
        }

        public override void Unregister() => _disposables.Dispose();

        public override PassiveEffectBase Clone()
        {
            var clone = new SelfInvincibleShieldPassive();
            CopyBaseFields(clone);
            return clone;
        }
    }
}
