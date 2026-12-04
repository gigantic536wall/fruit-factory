using System;
using UnityEngine;

namespace FruitFactory.Gameplay.Layout
{
    /// <summary>
    /// Числа раскладки в долях клетки. Живут в BoardConfig (Ф1, 1.6); значения по умолчанию
    /// дают клетку ≈ 196 px в портрете 1080 × 2340 (план: «около 200 px»).
    /// </summary>
    [Serializable]
    public sealed class LayoutSpec
    {
        [Min(1)] public int columns = 5;
        [Min(1)] public int rows = 7;

        [Header("Общие")]
        [Tooltip("Отступ от краёв безопасной зоны, в клетках.")]
        [Min(0f)] public float edgeMargin = 0.25f;
        [Tooltip("Верхняя полоса HUD: уровень, монеты, пауза.")]
        [Min(0f)] public float topBar = 1f;
        [Tooltip("Зазор между полем и заказами / ящиком: деревянная рамка поля выступает за клетки.")]
        [Min(0f)] public float boardGap = 0.4f;

        [Header("Портрет: заказы сверху, ящик снизу")]
        [Min(0f)] public float portraitOrders = 1.6f;
        [Min(0f)] public float portraitCrate = 1.8f;

        [Header("Альбом: ящик слева, заказы справа")]
        [Min(0f)] public float landscapeCrate = 2f;
        [Min(0f)] public float landscapeOrders = 3f;
    }
}
