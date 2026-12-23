using System.Collections.Generic;
using Feature.Card.Script;
using R3;

namespace Feature.Hero
{
    
    public class HeroClassLevel
    {
        private readonly Dictionary<AllHeroClass, ReactiveProperty<int>> _classLevels = new();

        public ReadOnlyReactiveProperty<int> GetLevel(AllHeroClass heroClass)
        {
            EnsureExists(heroClass);
            return _classLevels[heroClass];
        }

        public static Dictionary<AllHeroClass, int> CountDeckClasses(IEnumerable<CardStatsData> deck)
        {
            var counts = new Dictionary<AllHeroClass, int>();
            foreach (var card in deck)
            {
                if (!card || card.Origin != CardOrigin.Permanent) continue;
                var heroClass = ComboClassRequirements.ResolveClass(card.Specialization);
                if (!heroClass.HasValue || heroClass == AllHeroClass.All) continue;
                counts.TryGetValue(heroClass.Value, out int count);
                counts[heroClass.Value] = count + 1;
            }
            return counts;
        }

        public void RecalculateFromDeck(IEnumerable<CardStatsData> deck)
        {
            var counts = CountDeckClasses(deck);
            foreach (var key in counts.Keys)
                EnsureExists(key);
            foreach (var pair in _classLevels)
                pair.Value.Value = counts.TryGetValue(pair.Key, out int count) ? count : 0;
        }

        private void EnsureExists(AllHeroClass heroClass)
        {
            if (!_classLevels.ContainsKey(heroClass))
                _classLevels[heroClass] = new ReactiveProperty<int>(0);
        }
    }
}
