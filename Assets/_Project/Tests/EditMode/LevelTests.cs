using FruitFactory.Core.Random;
using FruitFactory.Gameplay.Board;
using FruitFactory.Gameplay.Commands;
using FruitFactory.Gameplay.Crate;
using FruitFactory.Gameplay.Level;
using FruitFactory.Gameplay.Moves;
using FruitFactory.Gameplay.Orders;
using FruitFactory.Gameplay.Recipes;
using NUnit.Framework;

namespace FruitFactory.Tests.EditMode
{
    public class LevelTests
    {
        private TestData _data;
        private BoardModel _board;
        private MoveCounter _moves;
        private LevelController _level;
        private MergeRules _rules;
        private OrderService _orders;

        [SetUp]
        public void SetUp()
        {
            _data = new TestData();
            _board = new BoardModel(5, 7, 10);
            _moves = new MoveCounter();
            _rules = new MergeRules(false);
            var crate = new CrateService(_board, _data.Crate, _moves);
            _orders = new OrderService(new OrderGenerator(new RecipeBook(_data.Recipes), _data.Chain, _data.Rules), 3);
            _level = new LevelController(_board, _rules, _moves, crate, new LevelFactory(_data.Curve), _orders, _data.Rules);
        }

        [TearDown]
        public void TearDown() => _data.Dispose();

        [Test]
        public void LevelFactory_ReadsBandAndRow_AndPlateausAfterLastRow()
        {
            var factory = new LevelFactory(_data.Curve);

            var first = factory.Create(1, 1);
            Assert.AreEqual((14, 2, 1, 3), (first.Moves, first.Orders, first.BaseLevel, first.OrderMinLevel));

            var plateau = factory.Create(20, 1);
            Assert.AreEqual(30, plateau.Moves, "после последней строки повторяется она же");
            Assert.AreEqual(2, plateau.BaseLevel, "полоса с 16-го уровня");
        }

        [Test]
        public void Seed_DependsOnLevelAndAttempt()
        {
            var factory = new LevelFactory(_data.Curve);

            Assert.AreEqual(factory.Create(3, 1).Seed, factory.Create(3, 1).Seed);
            Assert.AreNotEqual(factory.Create(3, 1).Seed, factory.Create(3, 2).Seed);
            Assert.AreNotEqual(factory.Create(3, 1).Seed, factory.Create(4, 1).Seed);
        }

        [Test]
        public void StartLayout_RespectsCounts_AndKeepsBottomRowFree()
        {
            var setup = new LevelFactory(_data.Curve).Create(2, 1);
            Assert.IsTrue(_board.Restore(StartLayoutBuilder.Build(_board, setup, new SeededRandom(setup.Seed))));

            var boxes = 0;
            var fruits = 0;
            for (var i = 0; i < _board.Count; i++)
            {
                if (_board[i].IsBox)
                    boxes++;
                if (_board[i].IsFruit)
                {
                    fruits++;
                    Assert.That(_board[i].Level, Is.InRange(setup.BaseLevel, setup.BaseLevel + 1));
                }

                if (_board.Y(i) == 0)
                    Assert.IsTrue(_board[i].IsEmpty, $"нижний ряд занят: {i}");
            }

            Assert.AreEqual(setup.Boxes, boxes);
            Assert.AreEqual(setup.StartFruits, fruits);
        }

        [Test]
        public void StartLevel_GoesToIntro_IssuesOrders_ThenBeginToPlaying()
        {
            _level.StartLevel(1);
            Assert.AreEqual(LevelState.Intro, _level.State);
            Assert.AreEqual(14, _moves.Left);
            Assert.AreEqual(2, _orders.Total);
            Assert.AreEqual(2, _orders.Issued, "2 заказа на 3 слота");

            _level.Begin();
            Assert.AreEqual(LevelState.Playing, _level.State);
        }

        [Test]
        public void ActionsIgnored_OutsidePlaying()
        {
            _level.StartLevel(1);

            Assert.AreEqual(CrateResult.NoMoves, _level.TapCrate());
            Assert.AreEqual(14, _moves.Left);
        }

        [Test]
        public void Win_OnlyByCompletingAllOrders()
        {
            StartEmpty();

            var guard = 0;
            while (!_orders.AllDone && guard++ < 20)
            {
                Assert.AreEqual(LevelState.Playing, _level.State);
                var slot = FirstOrderSlot();
                var order = _orders.Slots[slot];
                for (var part = 0; part < order.Count; part++)
                {
                    if (order.IsDone(part))
                        continue;
                    var cell = _board.Index(part, 3);
                    _board.Apply(new SpawnCommand(cell, order.LevelAt(part)));
                    Assert.IsTrue(_level.TryDeliver(cell, slot));
                    Assert.IsTrue(_board[cell].IsEmpty, "сданный фрукт освобождает клетку");
                }
            }

            Assert.AreEqual(LevelState.Won, _level.State);
        }

        [Test]
        public void Deliver_WrongFruit_IsRejected_AndFruitStays()
        {
            StartEmpty();
            var slot = FirstOrderSlot();
            _board.Apply(new SpawnCommand(0, 1)); // вишня в заказах уровня 1 не бывает

            Assert.IsFalse(_level.TryDeliver(0, slot));
            Assert.IsTrue(_board[0].IsFruit);
        }

        [Test]
        public void TapCard_DeliversAllWhenEveryFruitIsOnBoard()
        {
            StartEmpty();
            var slot = FirstOrderSlot();
            var order = _orders.Slots[slot];
            var completedBefore = _orders.Completed;

            Assert.IsFalse(_level.TryDeliverAll(slot), "на поле пусто");

            for (var part = 0; part < order.Count; part++)
                _board.Apply(new SpawnCommand(10 + part, order.LevelAt(part)));
            Assert.IsTrue(_level.TryDeliverAll(slot));

            Assert.AreEqual(completedBefore + 1, _orders.Completed);
            Assert.AreEqual(0, _board.CountFruits());
        }

        [Test]
        public void OutOfMoves_OnlyWhenNothingToMergeOrDeliver()
        {
            StartEmpty();
            _board.Apply(new SpawnCommand(10, 1));
            _board.Apply(new SpawnCommand(11, 1));
            _moves.Reset(1);
            _level.TapCrate();

            Assert.AreEqual(0, _moves.Left);
            Assert.AreEqual(LevelState.Playing, _level.State, "слить ещё можно");

            while (_level.State == LevelState.Playing && _level.HasMergeablePair())
            {
                var (a, b) = FirstPair();
                _level.TryDrop(a, b);
            }

            Assert.AreEqual(LevelState.OutOfMoves, _level.State);

            _level.AddMoves(5);
            Assert.AreEqual(LevelState.Playing, _level.State);
            Assert.AreEqual(5, _moves.Left);
        }

        [Test]
        public void NoMoves_ButDeliverableFruit_KeepsPlaying()
        {
            StartEmpty();
            var level = _orders.Slots[FirstOrderSlot()].LevelAt(0);
            _board.Apply(new SpawnCommand(20, level));
            _moves.Reset(1);
            _level.TapCrate();

            Assert.AreEqual(LevelState.Playing, _level.State);
        }

        [Test]
        public void Restart_NextAttempt_NewSeed_FreshMoves()
        {
            _level.StartLevel(2);
            var firstSeed = _level.Setup.Seed;
            _level.Begin();
            _level.TapCrate();

            _level.Restart();

            Assert.AreEqual(2, _level.Setup.Attempt);
            Assert.AreNotEqual(firstSeed, _level.Setup.Seed);
            Assert.AreEqual(30, _moves.Left);
            Assert.AreEqual(LevelState.Intro, _level.State);
        }

        [Test]
        public void Merge_OpensAdjacentBoxes()
        {
            StartEmpty();
            var cells = new int[35];
            cells[_board.Index(2, 3)] = BoardSnapshot.Encode(Cell.Fruit(1));
            cells[_board.Index(4, 3)] = BoardSnapshot.Encode(Cell.Fruit(1));
            cells[_board.Index(2, 4)] = BoardSnapshot.Encode(Cell.Box(2));
            cells[_board.Index(1, 3)] = BoardSnapshot.Encode(Cell.Box());
            cells[_board.Index(0, 0)] = BoardSnapshot.Encode(Cell.Box());
            _board.Restore(new BoardSnapshot { columns = 5, rows = 7, cells = cells });

            Assert.IsTrue(_level.TryDrop(_board.Index(4, 3), _board.Index(2, 3)));

            Assert.IsTrue(_board.Get(2, 4).IsFruit, "ящик с фруктом открылся");
            Assert.AreEqual(2, _board.Get(2, 4).Level);
            Assert.IsTrue(_board.Get(1, 3).IsEmpty, "пустой ящик исчез");
            Assert.IsTrue(_board.Get(0, 0).IsBox, "дальний ящик на месте");
        }

        [Test]
        public void Juicy_GivesBonusMove()
        {
            _rules.JuicyMerge = true;
            StartEmpty();
            _moves.Reset(3);
            _board.Apply(new SpawnCommand(_board.Index(2, 2), 1));
            _board.Apply(new SpawnCommand(_board.Index(2, 3), 1));
            _board.Apply(new SpawnCommand(_board.Index(0, 0), 1));

            _level.TryDrop(_board.Index(0, 0), _board.Index(2, 2));

            Assert.AreEqual(3 + _data.Rules.juicyBonusMoves, _moves.Left);
            Assert.AreEqual(2, _board.Get(2, 2).Level);
        }

        [Test]
        public void Drop_OnBox_IsRejected()
        {
            StartEmpty();
            var cells = new int[35];
            cells[0] = BoardSnapshot.Encode(Cell.Fruit(1));
            cells[1] = BoardSnapshot.Encode(Cell.Box());
            _board.Restore(new BoardSnapshot { columns = 5, rows = 7, cells = cells });

            Assert.IsFalse(_level.TryDrop(0, 1));
        }

        private void StartEmpty()
        {
            _level.StartLevel(1);
            _level.Begin();
            _board.Restore(new BoardSnapshot { columns = 5, rows = 7, cells = new int[35] });
        }

        private int FirstOrderSlot()
        {
            for (var i = 0; i < _orders.SlotCount; i++)
                if (_orders.Slots[i] != null)
                    return i;
            return -1;
        }

        private (int, int) FirstPair()
        {
            for (var i = 0; i < _board.Count; i++)
            for (var j = i + 1; j < _board.Count; j++)
                if (_rules.CanMerge(_board, i, j))
                    return (i, j);
            return (-1, -1);
        }
    }
}
