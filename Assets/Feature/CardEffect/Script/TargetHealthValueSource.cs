using System;

namespace Feature.CardEffect.Script
{
    /// <summary>
    /// Значение = текущее здоровье цели. Если цели нет (карта All / BoardPlace) — здоровье кастера.
    /// </summary>
    [Serializable]
    public class TargetHealthValueSource : IEffectValueSource
    {
        public int GetValue(EffectContext context) => (context.Target ?? context.Caster).HealthValue;
    }
}
