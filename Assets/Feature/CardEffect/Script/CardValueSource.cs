using System;
using UnityEngine;

namespace Feature.CardEffect.Script
{
    [Serializable]
    public sealed class CardValueSource : IEffectValueSource
    {
        public enum Slot { Value1 = 0, Value2 = 1, Value3 = 2 }

        [Tooltip("Читает выбранное значение карты, не сдвигая очередь Values для других эффектов.")]
        public Slot Value;

        public int GetValue(EffectContext context) => context.ValueAtOrDefault((int)Value);
    }
}
