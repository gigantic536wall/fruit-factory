using FruitFactory.Core.Random;
using FruitFactory.Gameplay.Board;

namespace FruitFactory.Gameplay.Level
{
    /// <summary>
    /// Стартовая раскладка по seed попытки: ящики-препятствия (в половине — фрукт b + 1) и стартовые фрукты
    /// b или b + 1. Нижний ряд у ящика всегда свободен.
    /// </summary>
    public static class StartLayoutBuilder
    {
        private const float BoxWithFruitChance = 0.5f;
        private const float StartFruitUpChance = 0.3f;

        public static BoardSnapshot Build(BoardModel board, LevelSetup setup, SeededRandom rng)
        {
            var snapshot = new BoardSnapshot { columns = board.Columns, rows = board.Rows, cells = new int[board.Count] };

            // Кандидаты — все клетки выше нижнего ряда, в случайном порядке (Фишер — Йейтс по seed).
            var candidates = new int[board.Count - board.Columns];
            for (var i = 0; i < candidates.Length; i++)
                candidates[i] = board.Columns + i;
            for (var i = candidates.Length - 1; i > 0; i--)
            {
                var j = rng.Range(0, i + 1);
                (candidates[i], candidates[j]) = (candidates[j], candidates[i]);
            }

            var up = System.Math.Min(setup.BaseLevel + 1, board.MaxLevel);
            var n = 0;
            for (var b = 0; b < setup.Boxes && n < candidates.Length; b++, n++)
            {
                var hidden = rng.NextFloat() < BoxWithFruitChance ? up : 0;
                snapshot.cells[candidates[n]] = BoardSnapshot.Encode(Cell.Box(hidden));
            }

            for (var f = 0; f < setup.StartFruits && n < candidates.Length; f++, n++)
            {
                var level = rng.NextFloat() < StartFruitUpChance ? up : setup.BaseLevel;
                snapshot.cells[candidates[n]] = BoardSnapshot.Encode(Cell.Fruit(level));
            }

            return snapshot;
        }
    }
}
