using System.Collections.Generic;
using FruitFactory.Gameplay.Data;
using UnityEngine;

namespace FruitFactory.Tests.EditMode
{
    /// <summary>
    /// Данные для тестов без ассетов проекта: цепочка из 10 фруктов с ценами плана, рецепты, правила, кривая.
    /// Всё созданное нужно отдать в Dispose.
    /// </summary>
    internal sealed class TestData : System.IDisposable
    {
        private static readonly int[] Prices = { 3, 3, 5, 10, 20, 40, 80, 0, 0, 0 };

        private readonly List<Object> _created = new List<Object>();

        public TestData()
        {
            Chain = Make<ChainData>();
            Chain.fruits = new FruitData[10];
            for (var i = 0; i < 10; i++)
            {
                var fruit = Make<FruitData>();
                fruit.id = "f" + (i + 1);
                fruit.level = i + 1;
                fruit.orderValue = Prices[i];
                Chain.fruits[i] = fruit;
            }

            Rules = Make<RulesConfig>();
            Recipes = Make<RecipeBookData>();
            Recipes.recipes = new[]
            {
                Recipe("mors", 2, 3, 1),
                Recipe("citrus", 4, 5, 1),
                Recipe("compote", 3, 6, 2),
                Recipe("salad", 5, 6, 2),
                Recipe("jam", 4, 7, 3),
                Recipe("smoothie", 6, 7, 3),
            };

            Crate = Make<CrateConfig>();
            Curve = Make<LevelCurve>();
            Curve.bands = new[]
            {
                new LevelCurve.Band { fromLevel = 1, baseLevel = 1, orderMinLevel = 3, orderMaxLevel = 4 },
                new LevelCurve.Band { fromLevel = 16, baseLevel = 2, orderMinLevel = 4, orderMaxLevel = 6 },
            };
            Curve.rows = new[]
            {
                new LevelCurve.Row { moves = 14, orders = 2, boxes = 0, startFruits = 3 },
                new LevelCurve.Row { moves = 30, orders = 4, boxes = 3, startFruits = 5 },
            };
        }

        public ChainData Chain { get; }
        public RulesConfig Rules { get; }
        public RecipeBookData Recipes { get; }
        public CrateConfig Crate { get; }
        public LevelCurve Curve { get; }

        public void Dispose()
        {
            foreach (var o in _created)
                Object.DestroyImmediate(o);
        }

        private RecipeData Recipe(string id, int a, int b, int tier)
        {
            var recipe = Make<RecipeData>();
            recipe.id = id;
            recipe.fruitA = Chain.fruits[a - 1];
            recipe.fruitB = Chain.fruits[b - 1];
            recipe.unlockTier = tier;
            return recipe;
        }

        private T Make<T>() where T : ScriptableObject
        {
            var so = ScriptableObject.CreateInstance<T>();
            _created.Add(so);
            return so;
        }
    }
}
