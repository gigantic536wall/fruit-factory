using UnityEngine;

namespace FruitFactory.Gameplay.Data
{
    /// <summary>Все рецепты игры (6 в MVP). Какие открыты, решает RecipeBook по уровню Сокового цеха.</summary>
    [CreateAssetMenu(menuName = "FruitFactory/Recipe Book", fileName = "RecipeBook")]
    public sealed class RecipeBookData : ScriptableObject
    {
        public RecipeData[] recipes = new RecipeData[0];
    }
}
