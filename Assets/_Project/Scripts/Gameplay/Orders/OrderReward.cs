using System;
using FruitFactory.Gameplay.Data;

namespace FruitFactory.Gameplay.Orders
{
    /// <summary>Награда заказа = Σ цена фрукта × множитель рецепта × (1 + бонус Витрины), до целого.</summary>
    public static class OrderReward
    {
        public static int Compute(ChainData chain, int levelA, int levelB, float recipeMultiplier, float shopBonus)
        {
            var sum = Price(chain, levelA) + (levelB > 0 ? Price(chain, levelB) : 0);
            var multiplier = levelB > 0 ? recipeMultiplier : 1f;
            return (int)Math.Round(sum * multiplier * (1f + shopBonus), MidpointRounding.AwayFromZero);
        }

        private static int Price(ChainData chain, int level)
        {
            var fruit = chain.Get(level);
            return fruit != null ? fruit.orderValue : 0;
        }
    }
}
