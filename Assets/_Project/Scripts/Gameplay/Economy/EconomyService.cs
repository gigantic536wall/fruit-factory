using System;
using FruitFactory.Gameplay.Save;

namespace FruitFactory.Gameplay.Economy
{
    /// <summary>Монеты: единственный способ их получить и потратить (Architecture Contract, п. 6).</summary>
    public sealed class EconomyService
    {
        private readonly GameProgress _progress;

        public EconomyService(GameProgress progress)
        {
            _progress = progress;
        }

        /// <summary>Новый баланс.</summary>
        public event Action<int> CoinsChanged;

        public int Coins => _progress.coins;

        public long TotalEarned => _progress.totalCoinsEarned;

        public void Add(int amount)
        {
            if (amount <= 0)
                return;
            _progress.coins += amount;
            _progress.totalCoinsEarned += amount;
            CoinsChanged?.Invoke(_progress.coins);
        }

        /// <summary>Прогресс заменён (загружено другое сохранение): сообщить новый баланс.</summary>
        public void Reload() => CoinsChanged?.Invoke(_progress.coins);

        public bool CanAfford(int price) => price >= 0 && _progress.coins >= price;

        public bool TrySpend(int price)
        {
            if (price < 0 || _progress.coins < price)
                return false;
            _progress.coins -= price;
            CoinsChanged?.Invoke(_progress.coins);
            return true;
        }
    }
}
