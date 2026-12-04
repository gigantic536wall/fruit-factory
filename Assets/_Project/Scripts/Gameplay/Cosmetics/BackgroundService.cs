using System;
using FruitFactory.Gameplay.Data;
using FruitFactory.Gameplay.Economy;
using FruitFactory.Gameplay.Monetization;
using FruitFactory.Gameplay.Save;

namespace FruitFactory.Gameplay.Cosmetics
{
    /// <summary>
    /// Фоны: бесплатный открыт сразу, остальные — за монеты (EconomyService) или за N просмотров рекламы.
    /// Владелец полей backgroundsOwned / backgroundAdViews / background в GameProgress.
    /// </summary>
    public sealed class BackgroundService
    {
        private readonly BackgroundsConfig _config;
        private readonly GameProgress _progress;
        private readonly EconomyService _economy;

        public BackgroundService(BackgroundsConfig config, GameProgress progress, EconomyService economy)
        {
            _config = config;
            _progress = progress;
            _economy = economy;
            Fit();
        }

        /// <summary>Купили, досмотрели рекламу или выбрали другой фон.</summary>
        public event Action Changed;

        public int Count => _config.entries.Length;

        public int Selected => Math.Max(0, Math.Min(_progress.background, Count - 1));

        public BackgroundsConfig.Entry Entry(int index) => _config.entries[index];

        public bool IsOwned(int index) => Entry(index).IsFree || _progress.backgroundsOwned[index];

        public int AdViews(int index) => _progress.backgroundAdViews[index];

        public bool CanBuy(int index) => !IsOwned(index) && Entry(index).price > 0 && _economy.CanAfford(Entry(index).price);

        public bool TryBuy(int index)
        {
            if (!CanBuy(index) || !_economy.TrySpend(Entry(index).price))
                return false;
            Unlock(index);
            return true;
        }

        /// <summary>Засчитать просмотр рекламы; на последнем фон открывается и сразу выбирается.</summary>
        public void AddAdView(int index)
        {
            if (IsOwned(index) || Entry(index).adViews <= 0)
                return;
            _progress.backgroundAdViews[index]++;
            if (_progress.backgroundAdViews[index] >= Entry(index).adViews)
                Unlock(index);
            else
                Changed?.Invoke();
        }

        public bool Select(int index)
        {
            if (index < 0 || index >= Count || !IsOwned(index) || index == Selected)
                return false;
            _progress.background = index;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Прогресс заменён (смена аккаунта) или фонов стало больше: массивы под число фонов.</summary>
        public void Reload()
        {
            Fit();
            Changed?.Invoke();
        }

        private void Unlock(int index)
        {
            _progress.backgroundsOwned[index] = true;
            _progress.background = index;
            Changed?.Invoke();
        }

        private void Fit()
        {
            _progress.backgroundsOwned = Resize(_progress.backgroundsOwned, Count);
            _progress.backgroundAdViews = Resize(_progress.backgroundAdViews, Count);
        }

        private static T[] Resize<T>(T[] array, int length)
        {
            if (array != null && array.Length == length)
                return array;
            var result = new T[length];
            if (array != null)
                Array.Copy(array, result, Math.Min(array.Length, length));
            return result;
        }
    }

    /// <summary>«Фон за рекламу»: Target — какой фон; награда — один просмотр в счёт открытия.</summary>
    public sealed class BackgroundAdOffer : RewardedOffer
    {
        private readonly BackgroundService _backgrounds;

        public BackgroundAdOffer(BackgroundService backgrounds)
        {
            _backgrounds = backgrounds;
        }

        public int Target { get; set; } = -1;

        public override string Id => "background";

        public override bool IsAvailable =>
            Target >= 0 && Target < _backgrounds.Count && !_backgrounds.IsOwned(Target) &&
            _backgrounds.Entry(Target).adViews > 0;

        public override void Grant() => _backgrounds.AddAdView(Target);
    }
}
