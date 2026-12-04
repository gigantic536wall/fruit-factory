using UnityEngine;

namespace FruitFactory.Gameplay.Data
{
    /// <summary>Монеты (раздел 6): цены фруктов в заказах лежат в FruitData.orderValue.</summary>
    [CreateAssetMenu(menuName = "FruitFactory/Economy Config", fileName = "EconomyConfig")]
    public sealed class EconomyConfig : ScriptableObject
    {
        [Tooltip("Монет за каждый оставшийся ход при победе.")]
        [Min(0)] public int coinsPerMoveLeft = 2;
        [Tooltip("Монет за победу сверх заказов.")]
        [Min(0)] public int winBonus = 10;
        [Tooltip("Первый фрукт вида: столько × ступень.")]
        [Min(0)] public int collectionBonusPerLevel = 10;
        [Tooltip("«Монеты ×2» за рекламу.")]
        [Min(1)] public int doubleCoinsMultiplier = 2;

        [Header("Коллекция")]
        [Tooltip("Сколько фруктов вида собрать, чтобы закрыть его карточку (счётчик «12/50»).")]
        [Min(1)] public int collectionGoal = 50;
        [Tooltip("Награда за закрытую карточку: столько × ступень.")]
        [Min(0)] public int collectionGoalRewardPerLevel = 30;

        [Header("Ежедневный бонус")]
        [Tooltip("Монеты за 1-й … 7-й день подряд; пропуск дня — снова с первого.")]
        public int[] dailyRewards = { 50, 60, 80, 100, 120, 150, 250 };
    }
}
