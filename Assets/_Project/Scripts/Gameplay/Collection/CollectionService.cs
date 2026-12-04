using System;
using FruitFactory.Gameplay.Board;
using FruitFactory.Gameplay.Data;
using FruitFactory.Gameplay.Economy;
using FruitFactory.Gameplay.Save;

namespace FruitFactory.Gameplay.Collection
{
    /// <summary>
    /// Книга фруктов: первый созданный фрукт каждой ступени (из ящика, слиянием, из ящика-препятствия)
    /// открывается и сразу даёт collectionBonusPerLevel × ступень монет — ровно один раз за вид. Каждый созданный
    /// фрукт идёт в счётчик карточки «12/50»; полная карточка — collectionGoalRewardPerLevel × ступень монет.
    /// Только слушает поле и начисляет монеты; поле не меняет, поэтому подписка на Changed не нарушает D24.
    /// </summary>
    public sealed class CollectionService
    {
        private readonly GameProgress _progress;
        private readonly EconomyService _economy;
        private readonly EconomyConfig _config;

        public CollectionService(GameProgress progress, EconomyService economy, EconomyConfig config, int maxLevel)
        {
            _progress = progress;
            _economy = economy;
            _config = config;
            if (_progress.discovered == null || _progress.discovered.Length != maxLevel)
                _progress.discovered = new bool[maxLevel];
            if (_progress.collected == null || _progress.collected.Length != maxLevel)
                _progress.collected = Resize(_progress.collected, maxLevel);
            if (_progress.collectedRewarded == null || _progress.collectedRewarded.Length != maxLevel)
                _progress.collectedRewarded = Resize(_progress.collectedRewarded, maxLevel);
        }

        /// <summary>Карточка вида собрана целиком (Goal штук): ступень и награда.</summary>
        public event Action<int, int> GoalReached;

        /// <summary>Сколько собрать каждого вида.</summary>
        public int Goal => Math.Max(1, _config.collectionGoal);

        /// <summary>Сколько фруктов этой ступени уже собрано (не больше Goal).</summary>
        public int Collected(int level) =>
            level >= 1 && level <= MaxLevel ? Math.Min(Goal, _progress.collected[level - 1]) : 0;

        /// <summary>Открыт новый вид: ступень и начисленный бонус — для карточки «Новый фрукт!».</summary>
        public event Action<int, int> Discovered;

        public int MaxLevel => _progress.discovered.Length;

        public bool IsDiscovered(int level) => level >= 1 && level <= MaxLevel && _progress.discovered[level - 1];

        public int CountDiscovered()
        {
            var count = 0;
            foreach (var d in _progress.discovered)
                if (d)
                    count++;
            return count;
        }

        public void Attach(BoardModel board) => board.Changed += OnBoardChanged;

        public void Detach(BoardModel board) => board.Changed -= OnBoardChanged;

        /// <summary>Отметить фрукт: счётчик карточки, награда за полную карточку; true — это первый такой.</summary>
        public bool Register(int level)
        {
            if (level < 1 || level > MaxLevel)
                return false;
            Count(level);
            if (_progress.discovered[level - 1])
                return false;

            _progress.discovered[level - 1] = true;
            var bonus = _config.collectionBonusPerLevel * level;
            _economy.Add(bonus);
            Discovered?.Invoke(level, bonus);
            return true;
        }

        private void Count(int level)
        {
            var i = level - 1;
            if (_progress.collected[i] < Goal)
                _progress.collected[i]++;
            if (_progress.collected[i] < Goal || _progress.collectedRewarded[i])
                return;
            _progress.collectedRewarded[i] = true;
            var reward = _config.collectionGoalRewardPerLevel * level;
            _economy.Add(reward);
            GoalReached?.Invoke(level, reward);
        }

        private static T[] Resize<T>(T[] array, int length)
        {
            var result = new T[length];
            if (array != null)
                Array.Copy(array, result, Math.Min(array.Length, length));
            return result;
        }

        private void OnBoardChanged(BoardModel board)
        {
            var events = board.Events;
            for (var i = 0; i < events.Count; i++)
            {
                var e = events[i];
                switch (e.Type)
                {
                    case BoardEventType.Spawned:
                    case BoardEventType.Merged:
                    case BoardEventType.BoxOpened:
                        Register(e.Level);
                        break;
                }
            }
        }
    }
}
