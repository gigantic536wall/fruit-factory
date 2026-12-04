using System;
using System.Collections.Generic;
using FruitFactory.Core.Random;
using FruitFactory.Gameplay.Board;
using FruitFactory.Gameplay.Crate;
using FruitFactory.Gameplay.Data;
using FruitFactory.Gameplay.Factory;
using FruitFactory.Gameplay.Level;
using FruitFactory.Gameplay.Moves;
using FruitFactory.Gameplay.Orders;
using FruitFactory.Gameplay.Recipes;

namespace FruitFactory.Gameplay.Simulation
{
    /// <summary>
    /// Порт модели баланса на C# поверх настоящих BoardModel, CrateService, OrderService и LevelController:
    /// игрок с ошибками проходит уровень с бесконечными ходами, а мы считаем, сколько тапов по ящику ему понадобилось.
    /// Ходы уровня = квантиль этого числа под целевую долю побед (раздел 6). Без вида и Unity-объектов.
    /// </summary>
    public sealed class BalanceSimulator
    {
        /// <summary>Попытка, которую игрок не закончил за столько тапов, считается проигранной (поле забилось).</summary>
        public const int TapLimit = 400;

        private const int Unlimited = 100000;
        private const int DecisionLimit = 5000;
        private const int MaxAttempts = 100;

        /// <summary>Доли из раздела 6: «монеты ×2» в 30 % побед, «+5 ходов» в 35 % попыток.</summary>
        public const float DoubleCoinsShare = 0.30f;
        public const float ExtraMovesShare = 0.35f;
        public const int RewardedExtraMoves = 5;

        /// <summary>Медианное состояние фабрики, под которое откалибрована LevelCurve (D29).</summary>
        public const int CalibrationPlaythroughs = 30;
        public const ulong CalibrationSeed = 2026;

        private readonly GameConfig _config;
        private readonly BoardModel _board;
        private readonly MergeRules _rules;
        private readonly MoveCounter _moves;
        private readonly LevelController _level;
        private readonly OrderService _orders;
        private readonly int[] _cellsByLevel;
        private readonly int[] _stationLevels;

        public BalanceSimulator(GameConfig config, int juiceTier)
        {
            _config = config;
            _board = new BoardModel(config.Board.Columns, config.Board.Rows, config.Chain.MaxLevel);
            _rules = new MergeRules(config.Rules.juicyMerge);
            _moves = new MoveCounter();
            var crate = new CrateService(_board, config.Crate, _moves);
            _orders = new OrderService(
                new OrderGenerator(new RecipeBook(config.Recipes), config.Chain, config.Rules), config.Rules.orderSlots);
            _level = new LevelController(_board, _rules, _moves, crate, new LevelFactory(config.LevelCurve), _orders,
                config.Rules) { JuiceTier = juiceTier };
            _cellsByLevel = new int[config.Chain.MaxLevel + 2];
            if (config.Factory != null)
            {
                _stationLevels = new int[config.Factory.stations.Length];
                _level.EffectsProvider = () => FactoryService.Compute(config.Factory, config.Crate, _stationLevels);
            }
        }

        /// <summary>
        /// Состояние фабрики как после n покупок по кругу Сад → Склад → Соковый цех → Витрина, затем Теплица (так покупает модель).
        /// Без FactoryConfig игнорируется.
        /// </summary>
        public void SetPurchases(int purchases)
        {
            if (_stationLevels == null)
                return;
            Array.Clear(_stationLevels, 0, _stationLevels.Length);
            // Четыре основных цеха — по кругу, как калибровалась кривая; Теплица и следующие — после них.
            var core = Math.Min(4, _stationLevels.Length);
            for (var n = 0; n < purchases; n++)
            {
                var station = n < core * 3 ? n % core : core + (n - core * 3) / 3;
                if (station < _stationLevels.Length)
                    _stationLevels[station]++;
            }
        }

        public FactoryEffects CurrentEffects =>
            _stationLevels == null ? default : FactoryService.Compute(_config.Factory, _config.Crate, _stationLevels);

        /// <summary>
        /// Прохождение подряд: попытки до победы, монеты за победы (×2 в doubleShare побед), «+5 ходов»
        /// в extraMovesShare попыток, покупки по кругу, как только хватает монет.
        /// purchaseLevel[n] — уровень, после победы на котором сделана (n+1)-я покупка (0 — не сделана);
        /// purchasesAtStart[L-1] — покупок к началу уровня L.
        /// </summary>
        public void Playthrough(int levels, PlayerProfile player, ulong seed, float doubleShare, float extraMovesShare,
            int extraMoves, int[] purchaseLevel, int[] purchasesAtStart)
        {
            var rng = new SeededRandom(seed);
            var coins = 0;
            var purchases = 0;
            var prices = _config.Factory.prices;
            Array.Clear(purchaseLevel, 0, purchaseLevel.Length);
            for (var level = 1; level <= levels; level++)
            {
                SetPurchases(purchases);
                purchasesAtStart[level - 1] = purchases;
                for (var attempt = 1; attempt <= MaxAttempts; attempt++)
                {
                    var taps = TapsNeeded(level, attempt, player, rng);
                    var moves = _config.LevelCurve.RowFor(level).moves + CurrentEffects.ExtraMoves;
                    if (taps > moves && taps < TapLimit && rng.NextFloat() < extraMovesShare)
                        moves += extraMoves;
                    if (taps > moves || taps >= TapLimit)
                        continue;

                    var reward = _orders.EarnedCoins + _config.Economy.coinsPerMoveLeft * (moves - taps) +
                                 _config.Economy.winBonus;
                    if (rng.NextFloat() < doubleShare)
                        reward *= _config.Economy.doubleCoinsMultiplier;
                    coins += reward;
                    break;
                }

                while (purchases < prices.Length && coins >= prices[purchases])
                {
                    coins -= prices[purchases];
                    if (purchases < purchaseLevel.Length)
                        purchaseLevel[purchases] = level;
                    purchases++;
                }
            }
        }

        /// <summary>Сколько тапов понадобилось на попытку; TapLimit — не прошёл.</summary>
        public int TapsNeeded(int levelNumber, int attempt, PlayerProfile player, SeededRandom playerRng)
        {
            _level.StartLevel(levelNumber, attempt);
            _level.Begin();
            _moves.Reset(Unlimited);

            var taps = 0;
            for (var decision = 0; decision < DecisionLimit && _level.State == LevelState.Playing; decision++)
            {
                if (TryDeliver(player, playerRng) || TryMerge(player, playerRng))
                    continue;

                if (taps >= TapLimit || _level.TapCrate() != CrateResult.Spawned)
                    return TapLimit;
                taps++;
            }

            return _level.State == LevelState.Won ? taps : TapLimit;
        }

        /// <summary>Медиана покупок к началу каждого уровня по нескольким прохождениям «среднего» игрока.</summary>
        public int[] MedianPurchases(int levels, int playthroughs, ulong seed)
        {
            var samples = new int[levels, playthroughs];
            var purchaseLevel = new int[_config.Factory.prices.Length];
            var atStart = new int[levels];
            for (var run = 0; run < playthroughs; run++)
            {
                Playthrough(levels, PlayerProfile.Average, seed + (ulong)run * 104729UL, DoubleCoinsShare,
                    ExtraMovesShare, RewardedExtraMoves, purchaseLevel, atStart);
                for (var l = 0; l < levels; l++)
                    samples[l, run] = atStart[l];
            }

            var median = new int[levels];
            var column = new int[playthroughs];
            for (var l = 0; l < levels; l++)
            {
                for (var run = 0; run < playthroughs; run++)
                    column[run] = samples[l, run];
                Array.Sort(column);
                median[l] = column[playthroughs / 2];
            }

            return median;
        }

        /// <summary>Распределение тапов по попыткам: отсортированный массив длины runs.</summary>
        public int[] Distribution(int levelNumber, int runs, PlayerProfile player, ulong seed, int purchases)
        {
            SetPurchases(purchases);
            return Distribution(levelNumber, runs, player, seed);
        }

        public int[] Distribution(int levelNumber, int runs, PlayerProfile player, ulong seed)
        {
            var rng = new SeededRandom(seed + (ulong)levelNumber * 7919UL);
            var result = new int[runs];
            for (var run = 0; run < runs; run++)
                result[run] = TapsNeeded(levelNumber, run + 1, player, rng);
            Array.Sort(result);
            return result;
        }

        /// <summary>Число ходов, при котором доля побед ближе всего к target.</summary>
        public static int MovesForWinRate(int[] sortedTaps, float target)
        {
            var index = (int)Math.Ceiling(target * sortedTaps.Length) - 1;
            index = Math.Clamp(index, 0, sortedTaps.Length - 1);
            var upper = Math.Max(1, sortedTaps[index]);

            // Ходы целые: «не ниже цели» систематически завышает долю побед. Берём ближайшее к цели из двух соседних.
            var lower = Math.Max(1, upper - 1);
            var upperError = Math.Abs(WinRate(sortedTaps, upper) - target);
            var lowerError = Math.Abs(WinRate(sortedTaps, lower) - target);
            return lowerError < upperError ? lower : upper;
        }

        public static float WinRate(int[] sortedTaps, int moves)
        {
            var wins = 0;
            foreach (var taps in sortedTaps)
                if (taps <= moves && taps < TapLimit)
                    wins++;
            return wins / (float)sortedTaps.Length;
        }

        /// <summary>Целевая доля побед уровня (таблица раздела 6), каждый 10-й — на 15 п. п. ниже.</summary>
        public static float TargetWinRate(int level)
        {
            float rate;
            if (level <= 5)
                rate = 0.97f;
            else if (level <= 15)
                rate = Lerp(0.88f, 0.77f, (level - 6) / 9f);
            else if (level <= 35)
                rate = Lerp(0.80f, 0.67f, (level - 16) / 19f);
            else
                rate = Lerp(0.70f, 0.58f, Math.Min(1f, (level - 36) / 24f));

            if (level % 10 == 0)
                rate -= 0.15f;
            return rate;
        }

        private static float Lerp(float a, float b, float t) => a + (b - a) * t;

        private bool TryDeliver(PlayerProfile player, SeededRandom rng)
        {
            for (var cell = 0; cell < _board.Count; cell++)
            {
                if (!_board[cell].IsFruit)
                    continue;
                var slot = _orders.FindSlotNeeding(_board[cell].Level);
                if (slot < 0)
                    continue;
                // Ошибка: вместо сдачи сливает нужный фрукт, если есть пара.
                if (rng.NextFloat() < player.MergeNeeded && MergePairOfLevel(_board[cell].Level))
                    return true;
                return _level.TryDeliver(cell, slot);
            }

            return false;
        }

        private bool TryMerge(PlayerProfile player, SeededRandom rng)
        {
            var full = _board.CountEmpty() == 0;
            if (!full && rng.NextFloat() < player.DelayMerges)
                return false;

            var maxNeeded = MaxNeededLevel();
            CountLevels();
            if (full)
            {
                // Поле забито: любой игрок сливает младшую пару, чтобы освободить клетку.
                for (var level = 1; level < _cellsByLevel.Length - 1; level++)
                    if (_cellsByLevel[level] >= 2 && MergePairOfLevel(level))
                        return true;
                return false;
            }

            for (var level = 1; level < _cellsByLevel.Length - 1; level++)
            {
                if (_cellsByLevel[level] < 2)
                    continue;
                var helps = level + 1 <= maxNeeded && !_orders.IsNeeded(level);
                var mistake = level + 1 > maxNeeded && rng.NextFloat() < player.MergeAboveOrders;
                if ((helps || mistake) && MergePairOfLevel(level))
                    return true;
            }

            return false;
        }

        private bool MergePairOfLevel(int level)
        {
            var first = -1;
            for (var cell = 0; cell < _board.Count; cell++)
            {
                if (!_board[cell].IsFruit || _board[cell].Level != level)
                    continue;
                if (first < 0)
                {
                    first = cell;
                    continue;
                }

                return _level.TryDrop(first, cell);
            }

            return false;
        }

        private int MaxNeededLevel()
        {
            var max = 0;
            foreach (var order in _orders.Slots)
            {
                if (order == null)
                    continue;
                for (var part = 0; part < order.Count; part++)
                    if (!order.IsDone(part) && order.LevelAt(part) > max)
                        max = order.LevelAt(part);
            }

            return max;
        }

        private void CountLevels()
        {
            Array.Clear(_cellsByLevel, 0, _cellsByLevel.Length);
            for (var cell = 0; cell < _board.Count; cell++)
                if (_board[cell].IsFruit && _board[cell].Level < _cellsByLevel.Length)
                    _cellsByLevel[_board[cell].Level]++;
        }

        /// <summary>Отчёт по полосам: доля побед с текущими ходами LevelCurve и с перерасчётными.</summary>
        public List<string> Report(int runs, PlayerProfile player, ulong seed)
        {
            var lines = new List<string>();
            var curve = _config.LevelCurve;
            for (var level = 1; level <= curve.rows.Length; level++)
            {
                var taps = Distribution(level, runs, player, seed);
                var moves = curve.RowFor(level).moves;
                lines.Add($"{level,2}: ходов {moves,3}  побед {WinRate(taps, moves):P0}  цель {TargetWinRate(level):P0}  " +
                          $"медиана тапов {taps[taps.Length / 2]}  → {MovesForWinRate(taps, TargetWinRate(level))}");
            }

            return lines;
        }
    }
}
