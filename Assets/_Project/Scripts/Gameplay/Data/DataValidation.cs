using System.Collections.Generic;

namespace FruitFactory.Gameplay.Data
{
    /// <summary>
    /// Проверка данных по правилам раздела 11: id уникальны; цепочка — 10 фруктов 1–10 по порядку; полосы кривой
    /// отсортированы, orderMin ≤ orderMax ≤ 10, у строк moves &gt; 0; рецепты из фруктов цепочки и попадают хотя бы
    /// в одну полосу; у цехов 3 уровня эффектов; цен ровно 15 и они растут; обучающие уровни корректны.
    /// Нет спрайтов (арт ещё не готов) — предупреждение, а не ошибка. Ключи локализации проверяет Tools → Validate Data.
    /// </summary>
    public static class DataValidation
    {
        public const int ChainLength = 10;
        public const int Purchases = 15;
        public const int StationTiers = 3;
        public const int StationSprites = 4;

        public sealed class Report
        {
            public readonly List<string> Errors = new List<string>();
            public readonly List<string> Warnings = new List<string>();

            public bool Ok => Errors.Count == 0;
        }

        public static Report Validate(GameConfig config)
        {
            var report = new Report();
            if (config == null)
            {
                report.Errors.Add("GameConfig не найден.");
                return report;
            }

            var missing = config.FindMissingReferences();
            if (missing.Length > 0)
                report.Errors.Add($"В GameConfig не заполнено:{missing}.");

            var ids = new HashSet<string>();
            Chain(config.Chain, ids, report);
            Curve(config.LevelCurve, report);
            Recipes(config.Recipes, config.Chain, config.LevelCurve, ids, report);
            Factory(config.Factory, ids, report);
            Tutorials(config, report);
            return report;
        }

        private static void Chain(ChainData chain, HashSet<string> ids, Report report)
        {
            if (chain == null)
                return;
            if (chain.fruits.Length != ChainLength)
                report.Errors.Add($"В цепочке {chain.fruits.Length} фруктов, нужно {ChainLength}.");
            for (var i = 0; i < chain.fruits.Length; i++)
            {
                var fruit = chain.fruits[i];
                if (fruit == null)
                {
                    report.Errors.Add($"Цепочка: пустое место {i + 1}.");
                    continue;
                }

                if (fruit.level != i + 1)
                    report.Errors.Add($"{fruit.name}: level {fruit.level}, по порядку должен быть {i + 1}.");
                Id(fruit.id, fruit.name, ids, report);
                if (fruit.sprite == null)
                    report.Warnings.Add($"{fruit.name}: нет спрайта.");
                if (fruit.silhouette == null)
                    report.Warnings.Add($"{fruit.name}: нет силуэта.");
            }
        }

        private static void Curve(LevelCurve curve, Report report)
        {
            if (curve == null)
                return;
            if (curve.bands.Length == 0 || curve.rows.Length == 0)
                report.Errors.Add("LevelCurve: нет полос или строк.");
            for (var i = 0; i < curve.bands.Length; i++)
            {
                var band = curve.bands[i];
                if (i == 0 && band.fromLevel != 1)
                    report.Errors.Add("LevelCurve: первая полоса должна начинаться с уровня 1.");
                if (i > 0 && band.fromLevel <= curve.bands[i - 1].fromLevel)
                    report.Errors.Add($"LevelCurve: полосы не отсортированы (полоса {i + 1}).");
                if (band.orderMinLevel > band.orderMaxLevel || band.orderMaxLevel > ChainLength)
                    report.Errors.Add($"LevelCurve: полоса {i + 1} — заказы {band.orderMinLevel}…{band.orderMaxLevel}.");
                if (band.baseLevel >= band.orderMinLevel)
                    report.Errors.Add($"LevelCurve: полоса {i + 1} — базовый фрукт не ниже заказов.");
            }

            for (var i = 0; i < curve.rows.Length; i++)
            {
                var row = curve.rows[i];
                if (row.moves <= 0 || row.orders <= 0)
                    report.Errors.Add($"LevelCurve: уровень {i + 1} — ходов {row.moves}, заказов {row.orders}.");
            }
        }

        private static void Recipes(RecipeBookData book, ChainData chain, LevelCurve curve, HashSet<string> ids,
            Report report)
        {
            if (book == null || chain == null)
                return;
            foreach (var recipe in book.recipes)
            {
                if (recipe == null)
                {
                    report.Errors.Add("RecipeBook: пустая ссылка.");
                    continue;
                }

                Id(recipe.id, recipe.name, ids, report);
                if (!InChain(chain, recipe.fruitA) || !InChain(chain, recipe.fruitB))
                {
                    report.Errors.Add($"{recipe.name}: фрукт не из цепочки.");
                    continue;
                }

                if (curve != null && !FitsAnyBand(curve, recipe))
                    report.Errors.Add($"{recipe.name}: не попадает ни в одну полосу кривой.");
            }
        }

        private static void Factory(FactoryConfig factory, HashSet<string> ids, Report report)
        {
            if (factory == null)
                return;
            foreach (var station in factory.stations)
            {
                if (station == null)
                {
                    report.Errors.Add("FactoryConfig: пустой цех.");
                    continue;
                }

                Id(station.id, station.name, ids, report);
                if (station.tiers.Length != StationTiers)
                    report.Errors.Add($"{station.name}: уровней {station.tiers.Length}, нужно {StationTiers}.");
                foreach (var tier in station.tiers)
                    if (tier == null || tier.effects.Length == 0)
                        report.Errors.Add($"{station.name}: уровень без эффектов.");
                var sprites = 0;
                foreach (var sprite in station.sprites)
                    if (sprite != null)
                        sprites++;
                if (sprites < StationSprites)
                    report.Warnings.Add($"{station.name}: спрайтов {sprites} из {StationSprites}.");
            }

            if (factory.prices.Length != Purchases)
                report.Errors.Add($"FactoryConfig: цен {factory.prices.Length}, нужно {Purchases}.");
            for (var i = 1; i < factory.prices.Length; i++)
                if (factory.prices[i] <= factory.prices[i - 1])
                    report.Errors.Add($"FactoryConfig: цена {i + 1} не больше предыдущей.");
        }

        private static void Tutorials(GameConfig config, Report report)
        {
            if (config.Tutorials == null || config.Board == null || config.Chain == null)
                return;
            foreach (var tutorial in config.Tutorials)
            {
                if (tutorial == null)
                {
                    report.Errors.Add("GameConfig: пустой обучающий уровень.");
                    continue;
                }

                var error = tutorial.Validate(config.Board.Columns, config.Board.Rows, config.Chain.MaxLevel);
                if (error.Length > 0)
                    report.Errors.Add(error);
            }
        }

        private static void Id(string id, string owner, HashSet<string> ids, Report report)
        {
            if (string.IsNullOrEmpty(id))
                report.Errors.Add($"{owner}: пустой id.");
            else if (!ids.Add(id))
                report.Errors.Add($"{owner}: id «{id}» уже занят.");
        }

        private static bool InChain(ChainData chain, FruitData fruit)
        {
            if (fruit == null)
                return false;
            foreach (var f in chain.fruits)
                if (f == fruit)
                    return true;
            return false;
        }

        /// <summary>Хотя бы одна часть рецепта в диапазоне заказов полосы, другая — не выше её максимума.</summary>
        private static bool FitsAnyBand(LevelCurve curve, RecipeData recipe)
        {
            foreach (var band in curve.bands)
            {
                var low = System.Math.Min(recipe.LevelA, recipe.LevelB);
                var high = System.Math.Max(recipe.LevelA, recipe.LevelB);
                if (high <= band.orderMaxLevel && low >= band.orderMinLevel - 1)
                    return true;
            }

            return false;
        }
    }
}
