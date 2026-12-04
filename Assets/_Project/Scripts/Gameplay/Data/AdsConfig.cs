using UnityEngine;

namespace FruitFactory.Gameplay.Data
{
    /// <summary>Реклама (раздел 14): правила interstitial и размеры наград rewarded. «×2 монет» — в EconomyConfig.</summary>
    [CreateAssetMenu(menuName = "FruitFactory/Ads Config", fileName = "AdsConfig")]
    public sealed class AdsConfig : ScriptableObject
    {
        [Header("Interstitial")]
        [Tooltip("Не чаще раза в столько секунд (отсчёт — с начала сессии).")]
        [Min(0f)] public float interstitialIntervalSec = 150f;
        [Tooltip("Обучение без рекламы: показывать с этого уровня.")]
        [Min(1)] public int interstitialMinLevel = 6;
        [Tooltip("Пауза после rewarded, прежде чем показать interstitial.")]
        [Min(0f)] public float interstitialAfterRewardedSec = 60f;

        [Header("Rewarded")]
        [Tooltip("«+N ходов на старт» на карточке уровня, раз за попытку.")]
        [Min(1)] public int startMoves = 3;
        [Tooltip("«+N ходов», когда ходы кончились.")]
        [Min(1)] public int extraMoves = 5;
        [Tooltip("Сколько раз за попытку можно взять «+N ходов».")]
        [Min(1)] public int extraMovesPerAttempt = 2;
        [Tooltip("«Монеты ×2» предлагается, если за уровень заработано не меньше.")]
        [Min(0)] public int doubleCoinsMinReward = 20;
    }
}
