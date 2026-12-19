using System;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Feature.Card.Script
{
    public enum CardUpgradeType
    {
        Value1, Value2, Value3, Cost, Health, Chakra, HandCardCount, Spells
    }

    [Serializable]
    public class CardUpgradeData
    {
        [Tooltip("Spells выбирает один из настроенных Value всех заклинаний существа.")]
        public CardUpgradeType Parameter;

        [TableColumnWidth(55), DisableIf(nameof(Parameter), CardUpgradeType.Spells)]
        [Tooltip("Изменение за одно улучшение. Для уменьшения укажи отрицательное число.")]
        public int Scale = 1;

        [TableColumnWidth(60), Min(0)]
        [Tooltip("Относительный вес. 0 исключает строку из выбора.")]
        public int Weight = 100;

        [TableColumnWidth(55), Min(-1), DisableIf(nameof(Parameter), CardUpgradeType.Spells)]
        [Tooltip("-1 — без лимита. Для роста задаёт максимум, для снижения — минимум.")]
        public int Limit = -1;

#if UNITY_EDITOR
        [NonSerialized, ShowInInspector, Sirenix.OdinInspector.ReadOnly, TableColumnWidth(65)]
        public string Chance;
#endif
    }
}
