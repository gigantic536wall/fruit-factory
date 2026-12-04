using System.Collections.Generic;
using System.Reflection;
using FruitFactory.Gameplay.Data;
using FruitFactory.UI.Localization;
using UnityEditor;
using UnityEngine;

namespace FruitFactory.Editor
{
    /// <summary>Tools → Validate Data: правила DataValidation + все ключи локализации заполнены на ru и en.</summary>
    internal static class DataValidator
    {
        private const string ConfigPath = "Assets/_Project/Data/Config/GameConfig.asset";

        [MenuItem("Tools/Validate Data")]
        public static void Run()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            var report = DataValidation.Validate(config);
            if (config != null)
                foreach (var key in MissingTranslations(config))
                    report.Errors.Add($"Нет перевода: {key}.");

            foreach (var warning in report.Warnings)
                Debug.LogWarning("[DataValidator] " + warning);
            foreach (var error in report.Errors)
                Debug.LogError("[DataValidator] " + error);
            Debug.Log($"[DataValidator] Ошибок: {report.Errors.Count}, предупреждений: {report.Warnings.Count}.");
        }

        private static List<string> MissingTranslations(GameConfig config)
        {
            var table = new Dictionary<string, LocalizationTable.Entry>();
            if (config.Localization != null)
                foreach (var entry in config.Localization.entries)
                    table[entry.key] = entry;

            var keys = new List<string>();
            foreach (var field in typeof(LocKeys).GetFields(BindingFlags.Public | BindingFlags.Static))
                if (field.IsLiteral && field.FieldType == typeof(string))
                    keys.Add((string)field.GetRawConstantValue());
            if (config.Chain != null)
                foreach (var fruit in config.Chain.fruits)
                    if (fruit != null)
                        keys.Add(LocKeys.Fruit(fruit.id));
            if (config.Factory != null)
                foreach (var station in config.Factory.stations)
                    if (station != null)
                        keys.Add(LocKeys.Station(station.id));
            if (config.Recipes != null)
                foreach (var recipe in config.Recipes.recipes)
                    if (recipe != null)
                        keys.Add(LocKeys.Recipe(recipe.id));

            var missing = new List<string>();
            foreach (var key in keys)
                if (!table.TryGetValue(key, out var entry) || string.IsNullOrEmpty(entry.ru) || string.IsNullOrEmpty(entry.en))
                    missing.Add(key);
            return missing;
        }
    }
}
