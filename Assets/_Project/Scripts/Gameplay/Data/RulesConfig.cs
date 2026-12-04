using UnityEngine;

namespace FruitFactory.Gameplay.Data
{
    /// <summary>Правила слияния и заказов (раздел 11 плана).</summary>
    [CreateAssetMenu(menuName = "FruitFactory/Rules Config", fileName = "RulesConfig")]
    public sealed class RulesConfig : ScriptableObject
    {
        [Header("Заказы")]
        [Min(1)] public int orderSlots = 3;
        [Min(1f)] public float recipeMultiplier = 1.5f;
        public bool partialRecipeDelivery = true;
        [Tooltip("Доля заказов-рецептов по уровню Сокового цеха 0–3 (раздел 7.6). В Ф5 переедет в FactoryConfig.")]
        public float[] recipeShareByTier = { 0f, 0.25f, 0.30f, 0.35f };
        [Tooltip("Уровень Сокового цеха, пока нет фабрики (Ф5): какие рецепты открыты.")]
        [Range(0, 3)] public int debugJuiceTier = 1;

        [Header("Слияние")]
        [Tooltip("«Сочное слияние»: третий такой же фрукт рядом с целью вливается тоже. В MVP выключено.")]
        public bool juicyMerge;
        [Min(0)] public int juicyBonusMoves = 1;
        [Tooltip("Монеты за слияние двух фруктов последней ступени (арбузов).")]
        [Min(0)] public int watermelonBonus = 100;
    }
}
