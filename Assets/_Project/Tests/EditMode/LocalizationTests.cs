using System.Collections.Generic;
using System.Reflection;
using FruitFactory.Gameplay.Data;
using FruitFactory.UI.Localization;
using NUnit.Framework;
using UnityEditor;

namespace FruitFactory.Tests.EditMode
{
    /// <summary>У каждого ключа LocKeys и у каждого фрукта, цеха и рецепта есть непустые ru и en в Loc_Main.</summary>
    public class LocalizationTests
    {
        private const string ConfigPath = "Assets/_Project/Data/Config/GameConfig.asset";

        [Test]
        public void EveryKey_HasRussianAndEnglish()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            var table = new Dictionary<string, LocalizationTable.Entry>();
            foreach (var entry in config.Localization.entries)
            {
                Assert.IsFalse(table.ContainsKey(entry.key), "Ключ повторяется: " + entry.key);
                table[entry.key] = entry;
            }

            var keys = new List<string>();
            foreach (var field in typeof(LocKeys).GetFields(BindingFlags.Public | BindingFlags.Static))
                if (field.IsLiteral && field.FieldType == typeof(string))
                    keys.Add((string)field.GetRawConstantValue());
            foreach (var fruit in config.Chain.fruits)
                keys.Add(LocKeys.Fruit(fruit.id));
            foreach (var station in config.Factory.stations)
                keys.Add(LocKeys.Station(station.id));
            foreach (var recipe in config.Recipes.recipes)
                keys.Add(LocKeys.Recipe(recipe.id));

            var missing = new List<string>();
            foreach (var key in keys)
            {
                LocalizationTable.Entry entry;
                if (!table.TryGetValue(key, out entry) || string.IsNullOrEmpty(entry.ru) || string.IsNullOrEmpty(entry.en))
                    missing.Add(key);
            }

            Assert.IsEmpty(missing, "Нет перевода: " + string.Join(", ", missing));
        }
    }
}
