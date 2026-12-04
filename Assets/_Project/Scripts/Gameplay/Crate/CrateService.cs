using FruitFactory.Core.Random;
using FruitFactory.Gameplay.Board;
using FruitFactory.Gameplay.Commands;
using FruitFactory.Gameplay.Data;
using FruitFactory.Gameplay.Moves;

namespace FruitFactory.Gameplay.Crate
{
    /// <summary>
    /// Тап по ящику: фрукт базовой ступени полосы b или b + 1 / b + 2 по шансам, после pityAfter базовых подряд —
    /// гарантированно b + 1; кладётся в ближайшую к ящику свободную клетку; списывает 1 ход.
    /// Порядок поиска клетки фиксирован: снизу вверх, в ряду — от центра к краям (левая раньше правой).
    /// </summary>
    public sealed class CrateService
    {
        private readonly BoardModel _board;
        private readonly CrateConfig _config;
        private readonly MoveCounter _moves;
        private readonly int[] _searchOrder;

        public CrateService(BoardModel board, CrateConfig config, MoveCounter moves)
        {
            _board = board;
            _config = config;
            _moves = moves;
            _searchOrder = BuildSearchOrder(board);
        }

        /// <summary>Сколько базовых фруктов выдано подряд; входит в снимок уровня.</summary>
        public int Streak { get; set; }

        /// <summary>Индекс выданного фрукта в последнем успешном тапе.</summary>
        public int LastCell { get; private set; } = -1;

        public CrateResult Tap(SeededRandom rng, int baseLevel, float p2, float p3)
        {
            if (!_moves.HasMoves)
                return CrateResult.NoMoves;

            var cell = FindFreeCell();
            if (cell < 0)
                return CrateResult.BoardFull;

            var level = RollLevel(rng, baseLevel, p2, p3);
            _board.Apply(new SpawnCommand(cell, level));
            _moves.TrySpend();
            LastCell = cell;
            return CrateResult.Spawned;
        }

        /// <summary>Шансы без улучшений Сада.</summary>
        public CrateResult Tap(SeededRandom rng, int baseLevel) => Tap(rng, baseLevel, _config.p2Base, _config.p3Base);

        public int RollLevel(SeededRandom rng, int baseLevel, float p2, float p3)
        {
            // Бросок делается всегда, даже под защитой от серий: последовательность генератора не зависит от неё.
            var roll = rng.NextFloat();
            int level;
            if (Streak >= _config.pityAfter)
                level = baseLevel + 1;
            else if (roll < p3)
                level = baseLevel + 2;
            else if (roll < p3 + p2)
                level = baseLevel + 1;
            else
                level = baseLevel;

            if (level > _board.MaxLevel)
                level = _board.MaxLevel;
            Streak = level == baseLevel ? Streak + 1 : 0;
            return level;
        }

        public int FindFreeCell()
        {
            for (var i = 0; i < _searchOrder.Length; i++)
                if (_board[_searchOrder[i]].IsEmpty)
                    return _searchOrder[i];
            return -1;
        }

        private static int[] BuildSearchOrder(BoardModel board)
        {
            var order = new int[board.Count];
            var center = (board.Columns - 1) / 2;
            var n = 0;
            for (var y = 0; y < board.Rows; y++)
            {
                order[n++] = board.Index(center, y);
                for (var d = 1; d < board.Columns; d++)
                {
                    if (center - d >= 0)
                        order[n++] = board.Index(center - d, y);
                    if (center + d < board.Columns)
                        order[n++] = board.Index(center + d, y);
                }
            }

            return order;
        }
    }
}
