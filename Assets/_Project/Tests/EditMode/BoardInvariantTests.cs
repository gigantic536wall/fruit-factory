using FruitFactory.Core.Random;
using FruitFactory.Gameplay.Board;
using FruitFactory.Gameplay.Commands;
using NUnit.Framework;

namespace FruitFactory.Tests.EditMode
{
    /// <summary>
    /// 10 000 случайных команд: поле остаётся корректным, события объясняют каждое изменение,
    /// а «вес» фруктов (сумма 2^ступень) меняется только так, как предписывает команда.
    /// </summary>
    public class BoardInvariantTests
    {
        private const int Steps = 10000;
        private const int MaxLevel = 10;

        [TestCase(false, 1UL)]
        [TestCase(false, 2026UL)]
        [TestCase(true, 7UL)]
        [TestCase(true, 99UL)]
        public void RandomCommands_KeepInvariants(bool juicy, ulong seed)
        {
            var board = new BoardModel(5, 7, MaxLevel);
            var rules = new MergeRules(juicy);
            var rng = new SeededRandom(seed);
            var mirror = new int[board.Count];
            var applied = new int[4];

            for (var step = 0; step < Steps; step++)
            {
                var kind = rng.Range(0, 4);
                var a = rng.Range(0, board.Count);
                var b = rng.Range(0, board.Count);
                var weightBefore = Weight(board);
                bool ok;
                switch (kind)
                {
                    case 0:
                        ok = board.Apply(new SpawnCommand(a, rng.Range(1, MaxLevel + 1)));
                        break;
                    case 1:
                        ok = board.Apply(new MoveCommand(a, b));
                        break;
                    case 2:
                        ok = board.Apply(new SwapCommand(a, b));
                        break;
                    default:
                        // Чтобы слияний было много, ищем пару для a.
                        b = FindPair(board, a, b);
                        ok = board.Apply(new MergeCommand(a, b, rules));
                        break;
                }

                if (!ok)
                {
                    AssertMirror(board, mirror, step);
                    continue;
                }

                applied[kind]++;
                Replay(board, mirror, step);
                AssertMirror(board, mirror, step);
                AssertWeight(board, weightBefore, step);
                AssertCellsValid(board, step);
            }

            Assert.Greater(applied[0], 100, "спавнов");
            Assert.Greater(applied[1], 100, "переносов");
            Assert.Greater(applied[2], 100, "обменов");
            Assert.Greater(applied[3], 100, "слияний");

            var restored = new BoardModel(5, 7, MaxLevel);
            Assert.IsTrue(restored.Restore(board.ToSnapshot()));
            for (var i = 0; i < board.Count; i++)
                Assert.AreEqual(BoardSnapshot.Encode(board[i]), BoardSnapshot.Encode(restored[i]));
        }

        private static int FindPair(BoardModel board, int a, int fallback)
        {
            if (!board.InRange(a) || !board[a].IsFruit)
                return fallback;
            for (var i = 0; i < board.Count; i++)
                if (i != a && board[i].IsFruit && board[i].Level == board[a].Level)
                    return i;
            return fallback;
        }

        /// <summary>Применяет события к зеркальному массиву: если вид делает то же самое, он совпадёт с моделью.</summary>
        private static void Replay(BoardModel board, int[] mirror, int step)
        {
            foreach (var e in board.Events)
            {
                switch (e.Type)
                {
                    case BoardEventType.Spawned:
                        Assert.AreEqual(0, mirror[e.To], $"шаг {step}: спавн в занятую");
                        mirror[e.To] = e.Level;
                        break;
                    case BoardEventType.Moved:
                        mirror[e.To] = mirror[e.From];
                        mirror[e.From] = 0;
                        break;
                    case BoardEventType.Swapped:
                        (mirror[e.From], mirror[e.To]) = (mirror[e.To], mirror[e.From]);
                        break;
                    case BoardEventType.Merged:
                        Assert.AreEqual(mirror[e.From], mirror[e.To], $"шаг {step}: слились разные");
                        mirror[e.From] = 0;
                        mirror[e.To] = e.Level;
                        break;
                    case BoardEventType.Absorbed:
                        mirror[e.From] = 0;
                        break;
                    case BoardEventType.TopMerged:
                        mirror[e.From] = 0;
                        mirror[e.To] = 0;
                        break;
                    default:
                        Assert.Fail($"шаг {step}: неожиданное событие {e}");
                        break;
                }
            }
        }

        private static void AssertMirror(BoardModel board, int[] mirror, int step)
        {
            for (var i = 0; i < board.Count; i++)
                Assert.AreEqual(mirror[i], board[i].IsFruit ? board[i].Level : 0, $"шаг {step}, клетка {i}");
        }

        private static void AssertWeight(BoardModel board, long before, int step)
        {
            long expected = before;
            foreach (var e in board.Events)
            {
                switch (e.Type)
                {
                    case BoardEventType.Spawned:
                        expected += 1L << e.Level;
                        break;
                    case BoardEventType.Absorbed:
                        // Три фрукта ступени L дают один L+1: вес падает на 2^L.
                        expected -= 1L << e.OtherLevel;
                        break;
                    case BoardEventType.TopMerged:
                        expected -= 2L << e.Level;
                        break;
                }
            }

            Assert.AreEqual(expected, Weight(board), $"шаг {step}: вес поля");
        }

        private static void AssertCellsValid(BoardModel board, int step)
        {
            for (var i = 0; i < board.Count; i++)
            {
                var cell = board[i];
                if (cell.IsFruit)
                    Assert.That(cell.Level, Is.InRange(1, MaxLevel), $"шаг {step}, клетка {i}");
            }
        }

        private static long Weight(BoardModel board)
        {
            long sum = 0;
            for (var i = 0; i < board.Count; i++)
                if (board[i].IsFruit)
                    sum += 1L << board[i].Level;
            return sum;
        }
    }
}
