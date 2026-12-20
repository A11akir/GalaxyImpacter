using System;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Feature.Card.Script
{
    public enum CardUpgradeType
    {
        Value1 = 0, Value2 = 1, Value3 = 2, Cost = 3, Health = 4
    }

    [Serializable]
    public class CardUpgradeData
    {
        [ValueDropdown("@Feature.Card.Script.CardUpgradeSystem.Parameters($root)")]
        public CardUpgradeType Parameter;

        [TableColumnWidth(55)]
        [Tooltip("Изменение за одно улучшение. Для уменьшения укажи отрицательное число.")]
        public int Scale = 1;

        [TableColumnWidth(60), Min(0)]
        [OnValueChanged("@Feature.Card.Script.CardUpgradeSystem.PreviewChances($root)")]
        [Tooltip("Относительный вес. 0 исключает строку из выбора.")]
        public int Weight = 100;

        [TableColumnWidth(55), MinValue(-1)]
        [Tooltip("Для роста 0 и -1 — без ограничения, положительное число — максимум. Для снижения — минимум, по умолчанию 0.")]
        public int Limit = -1;

#if UNITY_EDITOR
        [NonSerialized, ShowInInspector, Sirenix.OdinInspector.ReadOnly, TableColumnWidth(65)]
        public string Chance;
#endif
    }
}
