using FruitFactory.Gameplay.Data;

namespace FruitFactory.Gameplay.Orders
{
    /// <summary>
    /// Заказ: один фрукт или рецепт из двух. Рецепт сдаётся по частям — сданный фрукт остаётся на карточке.
    /// </summary>
    public sealed class Order
    {
        private readonly int[] _levels;
        private readonly bool[] _done;

        private Order(int id, RecipeData recipe, int[] levels, int reward)
        {
            Id = id;
            Recipe = recipe;
            _levels = levels;
            _done = new bool[levels.Length];
            Reward = reward;
        }

        public int Id { get; }

        /// <summary>Рецепт или null для простого заказа.</summary>
        public RecipeData Recipe { get; }

        public bool IsRecipe => Recipe != null;

        public int Count => _levels.Length;

        /// <summary>Награда в монетах (считается сразу; начисляется с Ф5).</summary>
        public int Reward { get; }

        public bool IsComplete
        {
            get
            {
                foreach (var done in _done)
                    if (!done)
                        return false;
                return true;
            }
        }

        public static Order Single(int id, int level, int reward) => new Order(id, null, new[] { level }, reward);

        public static Order FromRecipe(int id, RecipeData recipe, int reward) =>
            new Order(id, recipe, new[] { recipe.LevelA, recipe.LevelB }, reward);

        /// <summary>Заказ из сохранения: те же части и отметки сданного.</summary>
        public static Order Restore(int id, RecipeData recipe, int[] levels, bool[] done, int reward)
        {
            var order = new Order(id, recipe, (int[])levels.Clone(), reward);
            for (var i = 0; i < order._done.Length && done != null && i < done.Length; i++)
                order._done[i] = done[i];
            return order;
        }

        public int LevelAt(int part) => _levels[part];

        public bool IsDone(int part) => _done[part];

        /// <summary>Нужен ли ещё фрукт этой ступени.</summary>
        public bool NeedsLevel(int level)
        {
            for (var i = 0; i < _levels.Length; i++)
                if (!_done[i] && _levels[i] == level)
                    return true;
            return false;
        }

        /// <summary>Отметить сданный фрукт; возвращает номер части или -1, если такой не нужен.</summary>
        public int Deliver(int level)
        {
            for (var i = 0; i < _levels.Length; i++)
            {
                if (_done[i] || _levels[i] != level)
                    continue;
                _done[i] = true;
                return i;
            }

            return -1;
        }
    }
}
