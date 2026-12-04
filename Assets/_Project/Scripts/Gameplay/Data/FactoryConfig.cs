using UnityEngine;

namespace FruitFactory.Gameplay.Data
{
    /// <summary>Цеха и цены покупок: цена зависит от номера покупки, цех выбирает игрок (раздел 6).</summary>
    [CreateAssetMenu(menuName = "FruitFactory/Factory Config", fileName = "FactoryConfig")]
    public sealed class FactoryConfig : ScriptableObject
    {
        [Tooltip("Сад, Склад, Соковый цех, Витрина — порядок совпадает с GameProgress.stationLevels.")]
        public StationData[] stations = new StationData[5];

        [Tooltip("Цена n-й покупки; длина = сумма уровней всех цехов (12).")]
        public int[] prices = { 50, 120, 280, 480, 700, 1400, 1700, 1900, 2400, 3000, 3200, 3400, 3600, 3800, 4000 };
    }
}
