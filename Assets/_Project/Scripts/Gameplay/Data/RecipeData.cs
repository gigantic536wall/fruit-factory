using UnityEngine;

namespace FruitFactory.Gameplay.Data
{
    /// <summary>Рецепт из двух фруктов: заказ на оба, награда ×recipeMultiplier. Открывается уровнем Сокового цеха.</summary>
    [CreateAssetMenu(menuName = "FruitFactory/Recipe", fileName = "Recipe_")]
    public sealed class RecipeData : ScriptableObject
    {
        [Tooltip("Неизменный после релиза id.")]
        public string id;
        public string nameKey;
        public Sprite icon;
        public FruitData fruitA;
        public FruitData fruitB;
        [Tooltip("Уровень Сокового цеха, с которого рецепт появляется в заказах (1–3).")]
        [Range(1, 3)] public int unlockTier = 1;

        public int LevelA => fruitA != null ? fruitA.level : 0;

        public int LevelB => fruitB != null ? fruitB.level : 0;
    }
}
