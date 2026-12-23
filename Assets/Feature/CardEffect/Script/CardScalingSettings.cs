using System;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Feature.CardEffect.Script
{
    public enum CardScalingMode
    {
        Single = 0,
        CardCount = 1,
        CardLevel = 2
    }

    [Serializable]
    public sealed class CardScalingSettings
    {
        [Tooltip("Single — одна карта. Card Count — Value задаёт количество. Card Level — Value задаёт уровень каждой карты: 0 и 1 — базовая, 2 — одно улучшение.")]
        public CardScalingMode UpgradeType;

        [ShowIf(nameof(UpgradeType), CardScalingMode.CardLevel), Min(1)]
        public int Count = 1;
    }
}
