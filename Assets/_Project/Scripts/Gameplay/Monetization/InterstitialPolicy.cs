using FruitFactory.Gameplay.Data;

namespace FruitFactory.Gameplay.Monetization
{
    /// <summary>
    /// Когда можно показать interstitial (раздел 14): уровень ≥ interstitialMinLevel, прошло ≥ 150 с с прошлого
    /// показа (первый — через 150 с после начала сессии) и ≥ 60 с после rewarded. Время — в секундах сессии.
    /// </summary>
    public sealed class InterstitialPolicy
    {
        private readonly AdsConfig _config;
        private float _lastInterstitial;
        private float _lastRewarded = float.NegativeInfinity;

        public InterstitialPolicy(AdsConfig config)
        {
            _config = config;
        }

        public bool CanShow(int level, float now) =>
            level >= _config.interstitialMinLevel &&
            now - _lastInterstitial >= _config.interstitialIntervalSec &&
            now - _lastRewarded >= _config.interstitialAfterRewardedSec;

        public void OnInterstitialShown(float now) => _lastInterstitial = now;

        public void OnRewardedShown(float now) => _lastRewarded = now;
    }
}
