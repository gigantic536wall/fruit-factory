using System;

namespace FruitFactory.Gameplay.Moves
{
    /// <summary>Ходы попытки. Тратит их только ящик; добавляют реклама и Склад. Единственный владелец числа ходов.</summary>
    public sealed class MoveCounter
    {
        /// <summary>Новое число оставшихся ходов.</summary>
        public event Action<int> Changed;

        public int Left { get; private set; }

        public bool HasMoves => Left > 0;

        public void Reset(int moves)
        {
            Left = Math.Max(0, moves);
            Changed?.Invoke(Left);
        }

        public bool TrySpend(int amount = 1)
        {
            if (amount <= 0 || Left < amount)
                return false;
            Left -= amount;
            Changed?.Invoke(Left);
            return true;
        }

        public void Add(int amount)
        {
            if (amount <= 0)
                return;
            Left += amount;
            Changed?.Invoke(Left);
        }
    }
}
