using FruitFactory.Core.Random;
using FruitFactory.Gameplay.Board;
using FruitFactory.Gameplay.Commands;
using FruitFactory.Gameplay.Crate;
using FruitFactory.Gameplay.Data;
using FruitFactory.Gameplay.Moves;
using NUnit.Framework;
using UnityEngine;

namespace FruitFactory.Tests.EditMode
{
    public class CrateServiceTests
    {
        private BoardModel _board;
        private MoveCounter _moves;
        private CrateConfig _config;
        private CrateService _crate;

        [SetUp]
        public void SetUp()
        {
            _board = new BoardModel(5, 7, 10);
            _moves = new MoveCounter();
            _moves.Reset(100);
            _config = ScriptableObject.CreateInstance<CrateConfig>();
            _crate = new CrateService(_board, _config, _moves);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        [Test]
        public void Tap_SpawnsAtBottomCenter_AndSpendsMove()
        {
            var result = _crate.Tap(new SeededRandom(1), 1);

            Assert.AreEqual(CrateResult.Spawned, result);
            Assert.AreEqual(_board.Index(2, 0), _crate.LastCell);
            Assert.IsTrue(_board[_crate.LastCell].IsFruit);
            Assert.AreEqual(99, _moves.Left);
        }

        [Test]
        public void SearchOrder_BottomUp_CenterOut_LeftFirst()
        {
            var expected = new[]
            {
                _board.Index(2, 0), _board.Index(1, 0), _board.Index(3, 0), _board.Index(0, 0), _board.Index(4, 0),
                _board.Index(2, 1),
            };
            var rng = new SeededRandom(3);
            foreach (var cell in expected)
            {
                _crate.Tap(rng, 1);
                Assert.AreEqual(cell, _crate.LastCell);
            }
        }

        [Test]
        public void FullBoard_DoesNotSpendMove()
        {
            for (var i = 0; i < _board.Count; i++)
                _board.Apply(new SpawnCommand(i, 1 + i % 10));

            Assert.AreEqual(CrateResult.BoardFull, _crate.Tap(new SeededRandom(1), 1));
            Assert.AreEqual(100, _moves.Left);
        }

        [Test]
        public void NoMoves_DoesNothing()
        {
            _moves.Reset(0);

            Assert.AreEqual(CrateResult.NoMoves, _crate.Tap(new SeededRandom(1), 1));
            Assert.AreEqual(0, _board.CountFruits());
        }

        [Test]
        public void SkipsOccupiedAndBoxCells()
        {
            _board.Restore(new BoardSnapshot { columns = 5, rows = 7, cells = Row0Blocked() });

            _crate.Tap(new SeededRandom(1), 1);

            Assert.AreEqual(_board.Index(1, 0), _crate.LastCell, "центр — ящик-препятствие, следующая — слева");
        }

        private int[] Row0Blocked()
        {
            var cells = new int[35];
            cells[_board.Index(2, 0)] = BoardSnapshot.BoxBase;
            return cells;
        }

        [Test]
        public void Distribution_MatchesConfigWithPity_Within1Percent()
        {
            const int taps = 10000;
            var rng = new SeededRandom(2026);
            var up = 0;
            var longestBaseRun = 0;
            var run = 0;
            for (var i = 0; i < taps; i++)
            {
                var level = _crate.RollLevel(rng, 1, _config.p2Base, _config.p3Base);
                if (level == 1)
                {
                    run++;
                    longestBaseRun = Mathf.Max(longestBaseRun, run);
                }
                else
                {
                    up++;
                    run = 0;
                }
            }

            Assert.AreEqual(ExpectedUpShare(_config.p2Base, _config.pityAfter), up / (double)taps, 0.01);
            Assert.LessOrEqual(longestBaseRun, _config.pityAfter, "пяти базовых подряд не бывает");
        }

        [Test]
        public void P3_GivesTwoSteps()
        {
            var rng = new SeededRandom(5);
            var twoSteps = 0;
            for (var i = 0; i < 5000; i++)
                if (_crate.RollLevel(rng, 2, 0.25f, 0.05f) == 4)
                    twoSteps++;

            Assert.AreEqual(0.05, twoSteps / 5000.0, 0.01);
        }

        [Test]
        public void Level_IsClampedToChainTop()
        {
            _crate.Streak = _config.pityAfter;

            Assert.AreEqual(10, _crate.RollLevel(new SeededRandom(1), 10, 0f, 0f));
        }

        /// <summary>
        /// Доля фруктов b + 1 с защитой от серий: цикл «k базовых, затем не базовый» при k ≤ pityAfter.
        /// E[длина цикла] = Σ_{k&lt;pity} (k+1)·q^k·p + (pity+1)·q^pity, доля = 1 / E.
        /// </summary>
        private static double ExpectedUpShare(double p, int pity)
        {
            var q = 1 - p;
            double expectedLength = 0;
            for (var k = 0; k < pity; k++)
                expectedLength += (k + 1) * System.Math.Pow(q, k) * p;
            expectedLength += (pity + 1) * System.Math.Pow(q, pity);
            return 1 / expectedLength;
        }
    }
}
