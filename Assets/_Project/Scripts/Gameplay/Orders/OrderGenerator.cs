using System.Collections.Generic;
using FruitFactory.Core.Random;
using FruitFactory.Gameplay.Data;
using FruitFactory.Gameplay.Level;
using FruitFactory.Gameplay.Recipes;

namespace FruitFactory.Gameplay.Orders
{
    /// <summary>
    /// Новый заказ по полосе уровня и открытым рецептам (псевдокод раздела 7.4):
    /// с шансом recipeShare — подходящий рецепт, иначе фрукт ступени из полосы; три одинаковых заказа не бывает.
    /// </summary>
    public sealed class OrderGenerator
    {
        private const int MaxSameOrders = 2;

        private readonly RecipeBook _book;
        private readonly ChainData _chain;
        private readonly RulesConfig _rules;
        private int _nextId = 1;

        public OrderGenerator(RecipeBook book, ChainData chain, RulesConfig rules)
        {
            _book = book;
            _chain = chain;
            _rules = rules;
        }

        /// <summary>Книга рецептов: сохранение ссылается на рецепт по id.</summary>
        public RecipeBook Book => _book;

        public Order Next(LevelSetup setup, IReadOnlyList<Order> active, int juiceTier, float recipeShare,
            float shopBonus, SeededRandom rng)
        {
            if (_book != null && _book.CountUnlocked(juiceTier) > 0 && rng.NextFloat() < recipeShare)
            {
                var recipe = _book.PickFitting(juiceTier, setup.OrderMinLevel - 1, setup.OrderMaxLevel, rng);
                if (recipe != null)
                    return Order.FromRecipe(_nextId++, recipe,
                        OrderReward.Compute(_chain, recipe.LevelA, recipe.LevelB, _rules.recipeMultiplier, shopBonus));
            }

            var level = rng.Range(setup.OrderMinLevel, setup.OrderMaxLevel + 1);
            if (CountNeeding(active, level) >= MaxSameOrders)
                level = setup.OrderMinLevel;
            return Order.Single(_nextId++, level, OrderReward.Compute(_chain, level, 0, _rules.recipeMultiplier, shopBonus));
        }

        /// <summary>Заданный заказ на один фрукт (обучающие уровни).</summary>
        public Order Single(int level, float shopBonus) =>
            Order.Single(_nextId++, level, OrderReward.Compute(_chain, level, 0, _rules.recipeMultiplier, shopBonus));

        private static int CountNeeding(IReadOnlyList<Order> active, int level)
        {
            var count = 0;
            for (var i = 0; i < active.Count; i++)
                if (active[i] != null && active[i].NeedsLevel(level))
                    count++;
            return count;
        }
    }
}
