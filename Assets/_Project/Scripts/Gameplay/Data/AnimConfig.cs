using UnityEngine;

namespace FruitFactory.Gameplay.Data
{
    /// <summary>Длительности анимаций и параметры перетаскивания (раздел 11 плана).</summary>
    [CreateAssetMenu(menuName = "FruitFactory/Anim Config", fileName = "AnimConfig")]
    public sealed class AnimConfig : ScriptableObject
    {
        [Header("Длительности, с")]
        [Min(0f)] public float spawnSec = 0.15f;
        [Min(0f)] public float moveSec = 0.12f;
        [Min(0f)] public float mergeSec = 0.18f;
        [Min(0f)] public float deliverSec = 0.35f;

        [Header("Перетаскивание")]
        [Tooltip("Масштаб фрукта в руке.")]
        [Min(1f)] public float liftScale = 1.15f;
        [Tooltip("Насколько фрукт поднят над пальцем, в клетках.")]
        [Min(0f)] public float dragOffsetCells = 0.4f;
        [Tooltip("Радиус попадания в клетку при отпускании, в клетках.")]
        [Min(0f)] public float dropRadiusCells = 0.6f;
    }
}
