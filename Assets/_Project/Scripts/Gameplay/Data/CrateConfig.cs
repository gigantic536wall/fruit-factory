using UnityEngine;

namespace FruitFactory.Gameplay.Data
{
    /// <summary>Шансы ящика без улучшений Сада и защита от серий (раздел 6 плана).</summary>
    [CreateAssetMenu(menuName = "FruitFactory/Crate Config", fileName = "CrateConfig")]
    public sealed class CrateConfig : ScriptableObject
    {
        [Tooltip("Шанс фрукта b + 1 (b — базовый фрукт полосы).")]
        [Range(0f, 1f)] public float p2Base = 0.20f;
        [Tooltip("Шанс фрукта b + 2.")]
        [Range(0f, 1f)] public float p3Base;
        [Tooltip("После стольких базовых подряд следующий фрукт гарантированно b + 1.")]
        [Min(1)] public int pityAfter = 4;
    }
}
