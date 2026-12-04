using System;

namespace FruitFactory.Core.Interfaces
{
    /// <summary>
    /// Всё, что игра знает о платформе (Яндекс Игры или редактор): готовность, геймплей, реклама, язык, устройство.
    /// Gameplay и UI видят только этот интерфейс (D8); реализации — в сборке Platform.
    /// </summary>
    public interface IPlatformService
    {
        /// <summary>Платформа просит паузу (реклама, скрытая вкладка) или снимает её.</summary>
        event Action<bool> PauseRequested;

        /// <summary>Код языка из SDK («ru», «en», …).</summary>
        string LanguageCode { get; }

        bool IsMobile { get; }

        /// <summary>Игрок вошёл в аккаунт Яндекса (иначе гость с локальным и гостевым облачным сохранением).</summary>
        bool IsAuthorized { get; }

        /// <summary>Серверное время, мс Unix; 0 — платформа его не даёт.</summary>
        long ServerTimeMs { get; }

        /// <summary>Сменился аккаунт (вход, выбор другого профиля): сохранения нужно загрузить и слить заново.</summary>
        event Action AccountChanged;

        /// <summary>Игра загрузилась и готова к игре (LoadingAPI.ready).</summary>
        void NotifyGameReady();

        void GameplayStart();

        void GameplayStop();

        /// <summary>Межстраничная реклама; onClosed вызывается всегда (показана, пропущена или не загрузилась).</summary>
        void ShowInterstitial(Action onClosed);

        /// <summary>Облачная запись игрока; onLoaded(null) — данных нет или ошибка. Колбэк приходит всегда.</summary>
        void LoadCloud(Action<string> onLoaded);

        /// <summary>Записать в облако; flush — отправить сразу (перед рекламой, при скрытии вкладки).</summary>
        void SaveCloud(string data, bool flush);

        /// <summary>Короткая вибрация телефона (мс); на ПК и где не поддерживается — ничего.</summary>
        void Vibrate(int milliseconds);

        /// <summary>Диалог входа — только по кнопке «Войти» в настройках.</summary>
        void RequestAuth(Action<bool> onDone);

        /// <summary>Реклама за награду; onRewarded — только когда награда засчитана, onClosed — всегда.</summary>
        void ShowRewarded(string rewardId, Action onRewarded, Action onClosed);
    }
}
