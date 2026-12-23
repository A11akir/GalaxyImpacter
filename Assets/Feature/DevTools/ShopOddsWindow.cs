#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using Feature.Card.Script;
using Feature.GameSessionData;
using Feature.Hero;
using Feature.ShopGamePlay;
using UnityEditor;
using UnityEngine;

namespace Feature.DevTools
{
    public sealed class ShopOddsWindow : EditorWindow
    {
        private enum Page { Classes, Rarities, Cards }
        private static readonly string[] Pages = { "Классы", "Редкости", "Карты" };
        private static readonly string[] Rarities = { "Все редкости", "Common", "Hidden", "Anomalous", "Primordial" };
        private const float RowHeight = 24;
        private const float ColumnWidth = 82;

        private CheatPanel _panel;
        private GameSessionPlayerData _player;
        private IReadOnlyList<CardStatsData> _deck;
        private IReadOnlyDictionary<AllHeroClass, ShopClassWeights> _previousWeights;
        private ShopOddsSnapshot _current, _previous, _pinned;
        private Dictionary<AllHeroClass, int> _counts;
        private readonly List<AllHeroClass> _classes = new();
        private readonly Dictionary<AllHeroClass, string> _requirements = new();
        private string[] _classNames;
        private int _classIndex, _rarityIndex;
        private string _search = "";
        private Page _page;
        private Vector2 _scroll;
        private bool _sortChanges;
        private readonly List<Row> _rows = new();
        private ShopOddsSnapshot Baseline => _pinned ?? _previous ?? _current;

        private struct Row
        {
            public string Name, Detail, Tooltip;
            public double Before, Now;
            public AllHeroClass HeroClass;
            public CardRarity Rarity;
            public CardStatsData Card;
        }

        [MenuItem("Tools/Galaxy Impacter/Шансы магазина")]
        public static void Open()
        {
            var window = GetWindow<ShopOddsWindow>("Шансы магазина");
            window.minSize = new Vector2(730, 340);
            window.Show();
        }

        private void OnInspectorUpdate()
        {
            if (!EditorApplication.isPlaying) _panel = null;
            else if (!_panel) _panel = FindFirstObjectByType<CheatPanel>();
            var player = _panel ? _panel.ShopPlayer : null;
            if (player != null && !player.HeroClassPurchaseCount.StartingDeckCounted) player = null;
            if (player != _player)
            {
                _player = player;
                _deck = null;
                _current = _previous = _pinned = null;
                _previousWeights = null;
                _rows.Clear();
                Repaint();
            }
            if (player == null || _panel.ShopOffers == null || !_panel.ShopCatalog) return;
            if (_deck != player.MainHeroEntity().BaseDeck || _previousWeights != _panel.BeforePurchase)
                RefreshSnapshot();
        }

        private void RefreshSnapshot()
        {
            _deck = _player.MainHeroEntity().BaseDeck;
            _counts = HeroClassLevel.CountDeckClasses(_deck);
            var offers = _panel.ShopOffers;
            _current = new ShopOddsSnapshot(offers, offers.GetClassWeights());
            _previousWeights = _panel.BeforePurchase;
            _previous = _previousWeights == null ? null : new ShopOddsSnapshot(offers, _previousWeights);
            _classes.Clear();
            _classes.Add(AllHeroClass.All);
            _classes.AddRange(_current.Weights.Keys);
            _requirements.Clear();
            foreach (var pair in ComboClassRequirements.Requirements)
            {
                if (pair.Value.Count != 2) continue;
                var combo = ComboClassRequirements.ToAllHeroClass(pair.Key);
                if (!_classes.Contains(combo)) _classes.Add(combo);
                _requirements[combo] = string.Join("  +  ", pair.Value.Select(c =>
                {
                    var component = ComboClassRequirements.ToAllHeroClass(c);
                    return $"{component} {Count(component)}/{ShopCardOfferSystem.CardsPerComponent}";
                }));
            }
            _classes.Sort(1, _classes.Count - 1, Comparer<AllHeroClass>.Default);
            _classNames = _classes.Select(c => c == AllHeroClass.All ? "Все классы" : c.ToString()).ToArray();
            _classIndex = Mathf.Clamp(_classIndex, 0, _classes.Count - 1);
            BuildRows();
            Repaint();
        }

        private int Count(AllHeroClass c) => _counts.TryGetValue(c, out int n) ? n : 0;

        private void BuildRows()
        {
            _rows.Clear();
            var selected = _classes[_classIndex];
            if (_page == Page.Rarities)
            {
                for (var r = CardRarity.Common; r <= CardRarity.Primordial; r++)
                {
                    double chance = _current.RarityChance(selected, r);
                    double parent = _current.ClassChance(selected);
                    _rows.Add(new Row
                    {
                        Name = r.ToString(), Rarity = r, Now = chance, Before = Baseline.RarityChance(selected, r),
                        Detail = selected == AllHeroClass.All ? "Все классы" :
                            parent > 0 ? $"Внутри {selected}   {Percent(chance / parent)}" : "Класс закрыт"
                    });
                }
                return;
            }

            foreach (var c in _classes)
            {
                if (c == AllHeroClass.All) continue;
                if (_page == Page.Classes)
                {
                    _requirements.TryGetValue(c, out string requirement);
                    bool available = _current.Weights.TryGetValue(c, out var w);
                    _rows.Add(new Row
                    {
                        Name = c.ToString(), HeroClass = c, Now = _current.ClassChance(c), Before = Baseline.ClassChance(c),
                        Detail = available ? $"В колоде {Count(c)}     Вес {w.ClassWeight:0.###}" : requirement,
                        Tooltip = available
                            ? $"{requirement}\nВеса редкостей: Common {w.Common}, Hidden {w.Hidden}, Anomalous {w.Anomalous}, Primordial {w.Primordial}".Trim()
                            : "Условия открытия комбинации"
                    });
                    continue;
                }

                if (selected != AllHeroClass.All && c != selected) continue;
                foreach (var card in _panel.ShopCatalog.GetCardsByClass(c))
                {
                    if (!card || (_rarityIndex > 0 && (int)card.Rarity != _rarityIndex - 1)) continue;
                    string name = card.Name ?? card.name;
                    if (name.IndexOf(_search, StringComparison.OrdinalIgnoreCase) < 0) continue;
                    _rows.Add(new Row
                    {
                        Name = name, Card = card, Detail = $"{c}  ·  {card.Rarity}",
                        Tooltip = $"{name}  ·  Стоимость {card.BaseCost}\nШанс класса {Percent(_current.ClassChance(c))}" +
                            $"  ·  {c} + {card.Rarity} за слот {Percent(_current.RarityChance(c, card.Rarity))}\nНажми, чтобы открыть карту в инспекторе",
                        Now = _current.CardChance(card), Before = Baseline.CardChance(card)
                    });
                }
            }
            _rows.Sort((a, b) =>
            {
                int order = _sortChanges
                    ? Math.Abs(b.Now - b.Before).CompareTo(Math.Abs(a.Now - a.Before))
                    : b.Now.CompareTo(a.Now);
                return order != 0 ? order : string.CompareOrdinal(a.Name, b.Name);
            });
        }

        private void OnGUI()
        {
            if (!_panel || _current == null || !EditorApplication.isPlaying)
            {
                EditorGUILayout.HelpBox("Запусти игру и дождись начала матча. Для просмотра нужен CheatPanel в игровой сцене.", MessageType.Info);
                return;
            }

            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                GUILayout.Label($"Карт в колоде: {_deck.Count}     Общий вес: {_current.TotalWeight:0.###}", EditorStyles.boldLabel);
                GUILayout.FlexibleSpace();
                if (GUILayout.Button(_pinned == null ? "Запомнить шансы" : "К последней покупке", EditorStyles.toolbarButton))
                {
                    _pinned = _pinned == null ? _current : null;
                    BuildRows();
                }
                if (GUILayout.Button(new GUIContent("Пересчитать", "Без обновления витрины"), EditorStyles.toolbarButton))
                    RefreshSnapshot();
            }
            var last = _panel.LastPurchase;
            string purchase = last ? $"Последняя покупка: {last.Name} ({last.Rarity})" : "Покупок ещё не было";
            string comparison = _pinned != null ? "с сохранёнными шансами" : "с шансами до последней покупки";
            EditorGUILayout.LabelField($"{purchase}    ·    Сравнение {comparison}");

            EditorGUI.BeginChangeCheck();
            _page = (Page)GUILayout.Toolbar((int)_page, Pages, GUILayout.Height(24));
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                if (_page != Page.Classes)
                    _classIndex = EditorGUILayout.Popup(_classIndex, _classNames, EditorStyles.toolbarPopup, GUILayout.Width(170));
                if (_page == Page.Cards)
                {
                    _rarityIndex = EditorGUILayout.Popup(_rarityIndex, Rarities, EditorStyles.toolbarPopup, GUILayout.Width(128));
                    _search = EditorGUILayout.TextField(_search, EditorStyles.toolbarSearchField, GUILayout.MinWidth(110));
                }
                else GUILayout.Label(_page == Page.Classes ? "Выбери класс для разбивки по редкости" : "Выбери редкость для просмотра карт");
                GUILayout.FlexibleSpace();
                if (_page != Page.Rarities)
                    _sortChanges = GUILayout.Toggle(_sortChanges, "Сначала изменения", EditorStyles.toolbarButton);
            }
            if (EditorGUI.EndChangeCheck())
            {
                _scroll = Vector2.zero;
                BuildRows();
            }
            DrawTable();
            EditorGUILayout.LabelField($"Δ в процентных пунктах. За {ShopCardOfferSystem.OfferedCardsCount} — шанс увидеть хотя бы раз при следующем обновлении.", EditorStyles.miniLabel);
        }

        private void DrawTable()
        {
            float width = position.width - 18;
            float metrics = width - 4 * ColumnWidth;
            float detail = metrics * 0.46f;
            var header = EditorGUILayout.GetControlRect(false, RowHeight);
            GUI.Label(new Rect(6, header.y, detail, RowHeight), Pages[(int)_page], EditorStyles.boldLabel);
            GUI.Label(new Rect(detail, header.y, metrics - detail, RowHeight),
                _page == Page.Cards ? "Класс и редкость" : _page == Page.Classes ? "Вес / условия открытия" : "Доля в классе", EditorStyles.boldLabel);
            var titles = new[] { "До", "За слот", "Δ, п.п.", $"За {ShopCardOfferSystem.OfferedCardsCount}" };
            for (int i = 0; i < titles.Length; i++)
                GUI.Label(new Rect(metrics + i * ColumnWidth, header.y, ColumnWidth, RowHeight), titles[i], EditorStyles.boldLabel);

            var area = GUILayoutUtility.GetRect(0, 0, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            if (_rows.Count == 0)
            {
                GUI.Label(area, "По этим фильтрам карт нет.", EditorStyles.centeredGreyMiniLabel);
                return;
            }
            _scroll = GUI.BeginScrollView(area, _scroll, new Rect(0, 0, width, _rows.Count * RowHeight));
            int first = Mathf.Max(0, Mathf.FloorToInt(_scroll.y / RowHeight));
            int end = Mathf.Min(_rows.Count, Mathf.CeilToInt((_scroll.y + area.height) / RowHeight));
            int clicked = -1;
            for (int i = first; i < end; i++)
            {
                var row = _rows[i];
                float y = i * RowHeight;
                var rect = new Rect(0, y, width, RowHeight);
                if (rect.Contains(Event.current.mousePosition)) EditorGUI.DrawRect(rect, new Color(.2f, .55f, .9f, .18f));
                else if (i % 2 == 0) EditorGUI.DrawRect(rect, new Color(0, 0, 0, .08f));
                if (GUI.Button(rect, new GUIContent("", row.Tooltip ?? row.Name), GUIStyle.none)) clicked = i;
                GUI.Label(new Rect(6, y, detail - 6, RowHeight), row.Name);
                GUI.Label(new Rect(detail, y, metrics - detail, RowHeight), row.Detail, EditorStyles.miniLabel);
                GUI.Label(new Rect(metrics, y, ColumnWidth, RowHeight), Percent(row.Before));
                GUI.Label(new Rect(metrics + ColumnWidth, y, ColumnWidth, RowHeight), Percent(row.Now), EditorStyles.boldLabel);
                double delta = (row.Now - row.Before) * 100;
                var color = GUI.contentColor;
                if (Math.Abs(delta) >= 0.0005)
                    GUI.contentColor = delta > 0 ? new Color(.35f, .85f, .55f) : new Color(1f, .52f, .42f);
                GUI.Label(new Rect(metrics + 2 * ColumnWidth, y, ColumnWidth, RowHeight), delta.ToString("+0.###;-0.###;—"));
                GUI.contentColor = color;
                GUI.Label(new Rect(metrics + 3 * ColumnWidth, y, ColumnWidth, RowHeight), Percent(ShopOddsSnapshot.PerRefresh(row.Now)));
            }
            GUI.EndScrollView();
            if (clicked >= 0) SelectRow(_rows[clicked]);
        }

        private void SelectRow(Row row)
        {
            if (_page == Page.Cards)
            {
                Selection.activeObject = row.Card;
                EditorGUIUtility.PingObject(row.Card);
                return;
            }
            if (_page == Page.Classes) _classIndex = _classes.IndexOf(row.HeroClass);
            else _rarityIndex = (int)row.Rarity + 1;
            _page = _page == Page.Classes ? Page.Rarities : Page.Cards;
            _search = "";
            _scroll = Vector2.zero;
            BuildRows();
        }

        private static string Percent(double chance) => $"{chance * 100:0.###}%";
    }
}
#endif
