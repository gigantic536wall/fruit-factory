#if PLUGIN_YG_2
using System;
using System.Collections;
using FruitFactory.Core.Interfaces;
using FruitFactory.Core.Logging;
using UnityEngine;
using YG;

namespace FruitFactory.Yandex
{
    /// <summary>
    /// IPlatformService на PluginYG2 (D14): лежит в Assembly-CSharp рядом с плагином, игра видит только интерфейс.
    /// Облако — одно строковое поле SavesYG.fruitFactory с нашим конвертом; локальную копию ведёт SaveService.
    /// Реклама: onClosed вызывается всегда (показана, ошибка, таймер не истёк); награда — после закрытия.
    /// </summary>
    public sealed class YandexPlatformService : IPlatformService
    {
        private const float CloudTimeoutSec = 5f;

        private readonly MonoBehaviour _runner;
        private bool _dataReceived;
        private bool _authAtStart;
        private string _playerAtStart;
        private Action _interClosed;
        private Action _rewardedGrant;
        private Action _rewardedClosed;
        private bool _rewardedEarned;

        public YandexPlatformService(MonoBehaviour runner)
        {
            _runner = runner;
            _dataReceived = YG2.isSDKEnabled;
            YG2.onGetSDKData += OnSdkData;
            YG2.onPauseGame += paused => PauseRequested?.Invoke(paused);
            YG2.onCloseInterAdv += OnInterClosed;
            YG2.onErrorInterAdv += OnInterClosed;
            YG2.onCloseRewardedAdv += OnRewardedClosed;
            YG2.onErrorRewardedAdv += OnRewardedClosed;
            RememberAccount();
        }

        public event Action<bool> PauseRequested;

        public event Action AccountChanged;

        public string LanguageCode => YG2.envir.language;

        public bool IsMobile => YG2.envir.isMobile || YG2.envir.isTablet;

        public bool IsAuthorized => YG2.player.auth;

        public long ServerTimeMs => 0;

        public void NotifyGameReady() => YG2.GameReadyAPI();

        public void GameplayStart() => YG2.GameplayStart();

        public void GameplayStop() => YG2.GameplayStop();

        public void LoadCloud(Action<string> onLoaded)
        {
            if (_dataReceived)
            {
                onLoaded?.Invoke(CloudData());
                return;
            }

            _runner.StartCoroutine(WaitForData(onLoaded));
        }

        public void SaveCloud(string data, bool flush)
        {
            if (!YG2.isSDKEnabled)
                return;
            YG2.saves.fruitFactory = data;
            var storage = YG2.infoYG.Storage;
            var defaultFlush = storage.flush;
            storage.flush = flush;
            YG2.SaveProgress();
            storage.flush = defaultFlush;
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void FF_Vibrate(int milliseconds);

        public void Vibrate(int milliseconds) => FF_Vibrate(milliseconds);
#else
        public void Vibrate(int milliseconds)
        {
        }
#endif

        public void RequestAuth(Action<bool> onDone)
        {
            if (YG2.player.auth)
            {
                onDone?.Invoke(true);
                return;
            }

            YG2.OpenAuthDialog();
            onDone?.Invoke(YG2.player.auth);
        }

        public void ShowInterstitial(Action onClosed)
        {
            if (YG2.nowAdsShow || !YG2.isTimerAdvCompleted)
            {
                onClosed?.Invoke();
                return;
            }

            _interClosed = onClosed;
            YG2.InterstitialAdvShow();
        }

        public void ShowRewarded(string rewardId, Action onRewarded, Action onClosed)
        {
            if (YG2.nowAdsShow)
            {
                onClosed?.Invoke();
                return;
            }

            _rewardedEarned = false;
            _rewardedGrant = onRewarded;
            _rewardedClosed = onClosed;
            YG2.RewardedAdvShow(rewardId, () => _rewardedEarned = true);
        }

        private IEnumerator WaitForData(Action<string> onLoaded)
        {
            var waited = 0f;
            while (!_dataReceived && waited < CloudTimeoutSec)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }

            if (!_dataReceived)
                GameLog.Warning(nameof(YandexPlatformService), "Облако не ответило за 5 с — играем с локальной копией.");
            onLoaded?.Invoke(_dataReceived ? CloudData() : null);
        }

        private static string CloudData() =>
            string.IsNullOrEmpty(YG2.saves.fruitFactory) ? null : YG2.saves.fruitFactory;

        /// <summary>Повторные данные SDK с другим игроком — вход в аккаунт или смена профиля.</summary>
        private void OnSdkData()
        {
            if (!_dataReceived)
            {
                _dataReceived = true;
                RememberAccount();
                return;
            }

            if (YG2.player.auth == _authAtStart && YG2.player.id == _playerAtStart)
                return;
            RememberAccount();
            AccountChanged?.Invoke();
        }

        private void RememberAccount()
        {
            _authAtStart = YG2.player.auth;
            _playerAtStart = YG2.player.id;
        }

        private void OnInterClosed()
        {
            var callback = _interClosed;
            _interClosed = null;
            callback?.Invoke();
        }

        private void OnRewardedClosed()
        {
            var grant = _rewardedEarned ? _rewardedGrant : null;
            var closed = _rewardedClosed;
            _rewardedGrant = null;
            _rewardedClosed = null;
            _rewardedEarned = false;
            grant?.Invoke();
            closed?.Invoke();
        }
    }
}
#endif
