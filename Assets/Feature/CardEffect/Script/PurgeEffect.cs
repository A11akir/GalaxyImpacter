using System;
using UnityEngine;

namespace Feature.CardEffect.Script
{
    /// <summary>Фильтр цели выбирает владельца, фильтр источника — какие эффекты снять.</summary>
    [Serializable]
    public sealed class PurgeEffect : CardEffect
    {
        [SerializeField] private CardPickFilter _sourceFilter = new()
        {
            ClassSource = ClassSource.Manual,
            ManualClass = Hero.AllHeroClass.All,
            RaritySource = RaritySource.Any
        };

        public override void Execute(EffectContext context)
        {
            foreach (var target in ResolveTargets(context))
            {
                if (target == null) continue;
                var data = target.PassiveEffects;
                // Remove публикует новый список, текущий остаётся снимком.
                foreach (var passive in data.ActivePassives.CurrentValue)
                {
                    if (passive.SourceCard == null || !data.ActivePassives.CurrentValue.Contains(passive)) continue;
                    if (context.CardPoolPickSystem.MatchesFilter(passive.SourceCard, _sourceFilter, context))
                        data.Remove(passive);
                }
            }
        }
    }
}
