using System.Collections.Generic;
using FruitFactory.Core.Random;
using FruitFactory.Gameplay.Data;

namespace FruitFactory.Gameplay.Recipes
{
    /// <summary>Открытые рецепты по уровню Сокового цеха и выбор подходящего под полосу уровня.</summary>
    public sealed class RecipeBook
    {
        private readonly RecipeBookData _data;
        private readonly List<RecipeData> _fitting = new List<RecipeData>(8);

        public RecipeBook(RecipeBookData data)
        {
            _data = data;
        }

        public IReadOnlyList<RecipeData> All => _data.recipes;

        public int CountUnlocked(int juiceTier)
        {
            var count = 0;
            foreach (var recipe in _data.recipes)
                if (recipe != null && recipe.unlockTier <= juiceTier)
                    count++;
            return count;
        }

        /// <summary>
        /// Случайный открытый рецепт, оба фрукта которого в [minLevel, maxLevel]; null — подходящих нет.
        /// </summary>
        public RecipeData PickFitting(int juiceTier, int minLevel, int maxLevel, SeededRandom rng)
        {
            _fitting.Clear();
            foreach (var recipe in _data.recipes)
            {
                if (recipe == null || recipe.unlockTier > juiceTier)
                    continue;
                if (recipe.LevelA >= minLevel && recipe.LevelA <= maxLevel &&
                    recipe.LevelB >= minLevel && recipe.LevelB <= maxLevel)
                    _fitting.Add(recipe);
            }

            return _fitting.Count == 0 ? null : _fitting[rng.Range(0, _fitting.Count)];
        }

        public RecipeData FindById(string id)
        {
            foreach (var recipe in _data.recipes)
                if (recipe != null && recipe.id == id)
                    return recipe;
            return null;
        }
    }
}
