using System;
using System.Collections.Generic;
using FruitFactory.Core.Random;
using FruitFactory.Gameplay.Level;
using FruitFactory.Gameplay.Save;

namespace FruitFactory.Gameplay.Orders
{
    /// <summary>
    /// Слоты заказов уровня: на место закрытого приходит новый, пока не выдано Total. Владелец состояния заказов.
    /// </summary>
    public sealed class OrderService
    {
        private readonly OrderGenerator _generator;
        private readonly Order[] _slots;

        private LevelSetup _setup;
        private SeededRandom _rng;
        private int _juiceTier;
        private float _recipeShare;
        private float _shopBonus;

        public OrderService(OrderGenerator generator, int slots)
        {
            _generator = generator;
            _slots = new Order[Math.Max(1, slots)];
        }

        /// <summary>Любое изменение слотов (выдан, сдан фрукт, закрыт).</summary>
        public event Action Changed;

        /// <summary>Заказ в слоте закрыт.</summary>
        public event Action<int, Order> OrderCompleted;

        public IReadOnlyList<Order> Slots => _slots;

        public int SlotCount => _slots.Length;

        public int Total { get; private set; }

        public int Issued { get; private set; }

        public int Completed { get; private set; }

        public bool AllDone => Total > 0 && Completed >= Total;

        /// <summary>Сумма наград закрытых заказов попытки.</summary>
        public int EarnedCoins { get; private set; }

        public void Start(LevelSetup setup, SeededRandom rng, int juiceTier, float recipeShare, float shopBonus)
        {
            _setup = setup;
            _rng = rng;
            _juiceTier = juiceTier;
            _recipeShare = recipeShare;
            _shopBonus = shopBonus;
            Total = setup.Orders;
            Issued = 0;
            Completed = 0;
            EarnedCoins = 0;
            Array.Clear(_slots, 0, _slots.Length);
            for (var i = 0; i < _slots.Length; i++)
                Fill(i);
            Changed?.Invoke();
        }

        /// <summary>Состояние слотов для снимка уровня.</summary>
        public void Capture(LevelSnapshot snapshot)
        {
            snapshot.orders = new OrderState[_slots.Length];
            for (var i = 0; i < _slots.Length; i++)
            {
                var state = new OrderState();
                var order = _slots[i];
                if (order != null)
                {
                    state.id = order.Id;
                    state.recipeId = order.Recipe != null ? order.Recipe.id : string.Empty;
                    state.reward = order.Reward;
                    state.levels = new int[order.Count];
                    state.delivered = new bool[order.Count];
                    for (var part = 0; part < order.Count; part++)
                    {
                        state.levels[part] = order.LevelAt(part);
                        state.delivered[part] = order.IsDone(part);
                    }
                }

                snapshot.orders[i] = state;
            }

            snapshot.ordersIssued = Issued;
            snapshot.ordersDone = Completed;
            snapshot.earnedCoins = EarnedCoins;
        }

        /// <summary>Вернуть слоты из снимка; новые заказы дальше выдаёт генератор с восстановленным rng.</summary>
        public void Restore(LevelSetup setup, SeededRandom rng, int juiceTier, float recipeShare, float shopBonus,
            LevelSnapshot snapshot)
        {
            _setup = setup;
            _rng = rng;
            _juiceTier = juiceTier;
            _recipeShare = recipeShare;
            _shopBonus = shopBonus;
            Total = setup.Orders;
            Issued = snapshot.ordersIssued;
            Completed = snapshot.ordersDone;
            EarnedCoins = snapshot.earnedCoins;
            Array.Clear(_slots, 0, _slots.Length);
            var orders = snapshot.orders ?? Array.Empty<OrderState>();
            for (var i = 0; i < _slots.Length && i < orders.Length; i++)
            {
                var state = orders[i];
                if (state == null || state.levels == null || state.levels.Length == 0)
                    continue;
                var recipe = string.IsNullOrEmpty(state.recipeId) || _generator.Book == null
                    ? null
                    : _generator.Book.FindById(state.recipeId);
                _slots[i] = Order.Restore(state.id, recipe, state.levels, state.delivered, state.reward);
            }

            Changed?.Invoke();
        }

        public bool IsNeeded(int level)
        {
            foreach (var order in _slots)
                if (order != null && order.NeedsLevel(level))
                    return true;
            return false;
        }

        public bool CanDeliver(int slot, int level) =>
            slot >= 0 && slot < _slots.Length && _slots[slot] != null && _slots[slot].NeedsLevel(level);

        /// <summary>Первый слот, которому нужен фрукт этой ступени, или -1.</summary>
        public int FindSlotNeeding(int level)
        {
            for (var i = 0; i < _slots.Length; i++)
                if (CanDeliver(i, level))
                    return i;
            return -1;
        }

        public bool Deliver(int slot, int level)
        {
            if (!CanDeliver(slot, level))
                return false;

            var order = _slots[slot];
            order.Deliver(level);
            if (order.IsComplete)
            {
                Completed++;
                EarnedCoins += order.Reward;
                _slots[slot] = null;
                OrderCompleted?.Invoke(slot, order);
                Fill(slot);
            }

            Changed?.Invoke();
            return true;
        }

        private void Fill(int slot)
        {
            if (Issued >= Total)
                return;
            var fixedOrders = _setup.Tutorial != null ? _setup.Tutorial.orders : null;
            _slots[slot] = fixedOrders != null && Issued < fixedOrders.Length
                ? _generator.Single(fixedOrders[Issued], _shopBonus)
                : _generator.Next(_setup, _slots, _juiceTier, _recipeShare, _shopBonus, _rng);
            Issued++;
        }
    }
}
