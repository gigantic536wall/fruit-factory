using System;
using FruitFactory.Core;
using FruitFactory.Core.Interfaces;

namespace FruitFactory.Gameplay.Monetization
{
    /// <summary>
    /// Единственный вход в рекламу (раздел 14). Один активный запрос: повторное нажатие игнорируется. До показа —
    /// Pause(Ad), на которую SaveService отвечает flush; после закрытия — снятие паузы, и только если платформа сказала «награда
    /// засчитана», offer.Grant() ровно один раз и сохранение. Ошибка или раннее закрытие — без награды и без штрафа.
    /// </summary>
    public sealed class AdService
    {
        private readonly IPlatformService _platform;
        private readonly PauseService _pause;
        private readonly InterstitialPolicy _policy;
        private readonly Func<float> _clock;
        private readonly Action _save;

        /// <param name="clock">Секунды сессии (реальное время, а не игровое: пауза тоже идёт).</param>
        /// <param name="save">Немедленное сохранение (SaveService.Flush).</param>
        public AdService(IPlatformService platform, PauseService pause, InterstitialPolicy policy, Func<float> clock,
            Action save)
        {
            _platform = platform;
            _pause = pause;
            _policy = policy;
            _clock = clock;
            _save = save;
        }

        /// <summary>Реклама показывается: интерфейс закрыт блокером.</summary>
        public event Action<bool> ShowingChanged;

        public bool IsShowing { get; private set; }

        /// <summary>
        /// Показать rewarded за offer. false — запрос не создан (уже идёт реклама или награда недоступна).
        /// onDone(true) — награда выдана, onDone(false) — реклама не показалась или закрыта раньше.
        /// </summary>
        public bool TryShowRewarded(RewardedOffer offer, Action<bool> onDone)
        {
            if (IsShowing || offer == null || !offer.IsAvailable)
                return false;

            Begin();
            var earned = false;
            var finished = false;
            _platform.ShowRewarded(offer.Id, () => earned = true, () =>
            {
                if (finished)
                    return;
                finished = true;
                End();
                if (earned && offer.IsAvailable)
                {
                    offer.Grant();
                    _policy.OnRewardedShown(_clock());
                    _save?.Invoke();
                }
                else
                {
                    earned = false;
                }

                onDone?.Invoke(earned);
            });
            return true;
        }

        /// <summary>
        /// Interstitial в логической паузе («Дальше», «Заново», «Меню»). onDone вызывается всегда — после рекламы или
        /// сразу, если правила её не разрешают.
        /// </summary>
        public void ShowInterstitial(int level, Action onDone)
        {
            if (IsShowing || !_policy.CanShow(level, _clock()))
            {
                onDone?.Invoke();
                return;
            }

            Begin();
            var finished = false;
            _platform.ShowInterstitial(() =>
            {
                if (finished)
                    return;
                finished = true;
                End();
                _policy.OnInterstitialShown(_clock());
                onDone?.Invoke();
            });
        }

        /// <summary>Pause(Ad) сохраняет всё сразу: SaveService делает flush на любой переход в паузу.</summary>
        private void Begin()
        {
            IsShowing = true;
            _pause.Pause(PauseReason.Ad);
            ShowingChanged?.Invoke(true);
        }

        private void End()
        {
            IsShowing = false;
            _pause.Resume(PauseReason.Ad);
            ShowingChanged?.Invoke(false);
        }
    }
}
