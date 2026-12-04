using System;
using FruitFactory.Core.Interfaces;
using FruitFactory.Core.Logging;
using FruitFactory.Core.Storage;

namespace FruitFactory.Platform.Simulation
{
    /// <summary>Чем кончится следующая реклама в симуляции.</summary>
    public enum AdOutcome
    {
        /// <summary>Досмотрена: награда засчитана.</summary>
        Rewarded = 0,

        /// <summary>Закрыта раньше — без награды.</summary>
        Closed = 1,

        /// <summary>Не загрузилась.</summary>
        Failed = 2,
    }

    /// <summary>
    /// Платформа для редактора и билдов без Яндекса: реклама «показывается» мгновенно с заданным исходом,
    /// облако — отдельный ключ локального хранилища, вход в аккаунт всегда успешен. Позволяет играть и тестировать
    /// без SDK (D8).
    /// </summary>
    public sealed class EditorPlatformService : IPlatformService
    {
        public const string CloudKey = "ff_cloud_sim";

        private readonly ISaveStorage _cloud;

        public EditorPlatformService(string languageCode = "ru", bool isMobile = false, ISaveStorage cloud = null)
        {
            LanguageCode = languageCode;
            IsMobile = isMobile;
            _cloud = cloud ?? new PlayerPrefsStorage();
        }

        public event Action<bool> PauseRequested;

        public event Action AccountChanged;

        public string LanguageCode { get; }

        public bool IsMobile { get; }

        public bool IsAuthorized { get; private set; }

        public long ServerTimeMs => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        public bool GameplayActive { get; private set; }

        public int InterstitialsShown { get; private set; }

        public int RewardedShown { get; private set; }

        public int CloudWrites { get; private set; }

        /// <summary>Исход rewarded в симуляции (debug-настройка и тесты).</summary>
        public AdOutcome RewardedOutcome { get; set; } = AdOutcome.Rewarded;

        public void NotifyGameReady() => GameLog.Info(nameof(EditorPlatformService), "GameReady");

        public void GameplayStart() => GameplayActive = true;

        public void GameplayStop() => GameplayActive = false;

        public void LoadCloud(Action<string> onLoaded) => onLoaded?.Invoke(_cloud.Read(CloudKey));

        public void SaveCloud(string data, bool flush)
        {
            CloudWrites++;
            _cloud.Write(CloudKey, data);
        }

        public int Vibrations { get; private set; }

        public void Vibrate(int milliseconds) => Vibrations++;

        public void RequestAuth(Action<bool> onDone)
        {
            IsAuthorized = true;
            onDone?.Invoke(true);
            AccountChanged?.Invoke();
        }

        public void ShowInterstitial(Action onClosed)
        {
            InterstitialsShown++;
            GameLog.Info(nameof(EditorPlatformService), "Interstitial (симуляция)");
            onClosed?.Invoke();
        }

        public void ShowRewarded(string rewardId, Action onRewarded, Action onClosed)
        {
            RewardedShown++;
            GameLog.Info(nameof(EditorPlatformService), $"Rewarded «{rewardId}» (симуляция): {RewardedOutcome}");
            if (RewardedOutcome == AdOutcome.Rewarded)
                onRewarded?.Invoke();
            onClosed?.Invoke();
        }

        /// <summary>Для тестов: изобразить паузу от платформы.</summary>
        public void SimulatePause(bool paused) => PauseRequested?.Invoke(paused);
    }
}
