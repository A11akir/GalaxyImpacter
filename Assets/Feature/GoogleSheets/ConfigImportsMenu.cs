using System.Collections.Generic;
using System.Linq;
using Feature.Card.Script;
using Feature.Data;
using Feature.Hero;
using UnityEditor;
using UnityEngine;

namespace Feature.GoogleSheets
{
#if UNITY_EDITOR
    public class ConfigImportsMenu
    {
        private static string spreadsheetId = "1a7yYFInQjZXkeCFavpWwcT91aE90bWddaxrV4Pu-9Lw";
        private static List<string> itemsSheetsName;
        private static string credentialsPath = "galaxyimpacter-62f8e96881c2.json";

        [MenuItem("GoogleSheets/Import All Configs")]
        private static async void LoadItemsSettings()
        {
            var sheetsImporter = new GoogleSheetsImporter(credentialsPath, spreadsheetId);
            itemsSheetsName = await sheetsImporter.GetSheetNames();

            var gameSetting = new AllGameConfig();
            var parsers = new Dictionary<string, IGoggleSheetsParser>();

            foreach (var sheet in itemsSheetsName)
            {
                IGoggleSheetsParser parser = sheet switch
                {
                    "HeroStats"   => new StatsMinionParser(gameSetting),
                    "SpellStats"  => new SpellParser(gameSetting),
                    "MinionStats" => new MinionParser(gameSetting),
                    "Items"       => new ItemParser(gameSetting),
                    _             => null
                };

                if (parser == null)
                {

                    continue;
                }

                await sheetsImporter.DownloadAndParseSheet(sheet, parser);
                parsers[sheet] = parser;
            }

            var applyOrder = new[] { "HeroStats", "MinionStats", "SpellStats", "Items" };

            foreach (var sheet in applyOrder)
            {
                if (parsers.TryGetValue(sheet, out var parser))
                {
                    parser.ApplyToSO();
                    Debug.Log($"✅ Applied: {sheet}");
                }
            }
            
            var gameData = AssetDatabase.FindAssets("t:GameData")
                .Select(guid => AssetDatabase.LoadAssetAtPath<GameData>(AssetDatabase.GUIDToAssetPath(guid)))
                .FirstOrDefault(x => x != null);

            if (gameData == null)
            {
                Debug.LogError("GameData asset not found!");
                return;
            }

            var allCards = AssetDatabase.FindAssets("t:CardStatsData",
                    new[] { "Assets/Feature/Card/Resources/Configs" })
                .Select(guid => AssetDatabase.LoadAssetAtPath<CardStatsData>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(c => c != null)
                .ToList();

            PopulateGameDataLists(gameData, allCards);
        }

        private static void PopulateGameDataLists(GameData gameData, List<CardStatsData> allCards)
        {
            gameData.baseCards.Clear();
            gameData.alchemistCards.Clear();
            gameData.assassinCards.Clear();
            gameData.earthMageCards.Clear();
            gameData.explorerCards.Clear();
            gameData.fireMageCards.Clear();
            gameData.monsterCards.Clear();
            gameData.warriorCards.Clear();
            gameData.waterMageCards.Clear();
            gameData.windMageCards.Clear();
            gameData.lightningMageCards.Clear();
            gameData.metalMageCards.Clear();
            gameData.abyssLordCards.Clear();
            gameData.timeMageCards.Clear();
            gameData.witcherCards.Clear();
            gameData.dragonbornCards.Clear();
            gameData.gravityMageCards.Clear();
            gameData.supremeAlchemistCards.Clear();
            gameData.invincibleWandererCards.Clear();
            gameData.absolutePredatorCards.Clear();
            gameData.deathKingCards.Clear();
            gameData.avatarCards.Clear();
            gameData.allCards.Clear();

            foreach (var card in allCards)
            {
                if (card == null) continue;
                gameData.allCards.Add(card);

                var specs = card.Specialization;
                if (specs == null || specs.Count == 0) continue;
                if (!card.InCollection && !(specs.Count == 1 && specs[0] == AllHeroClass.All)) continue;

                var heroClass = ComboClassRequirements.ResolveClass(specs);
                if (heroClass.HasValue && System.Enum.IsDefined(typeof(AllHeroClass), heroClass.Value))
                    gameData.GetCardsByClass(heroClass.Value).Add(card);
                else
                    Debug.LogWarning($"No class for card '{card.Name}' specs: {string.Join(", ", specs)}");
            }

            EditorUtility.SetDirty(gameData);
            AssetDatabase.SaveAssets();
            Debug.Log($"✅ GameData populated: {gameData.allCards.Count} cards total");
        }
    }
#endif
}