using FruitFactory.Gameplay.Board;
using FruitFactory.Gameplay.Commands;
using NUnit.Framework;

namespace FruitFactory.Tests.EditMode
{
    public class BoardCommandTests
    {
        private BoardModel _board;
        private MergeRules _rules;

        [SetUp]
        public void SetUp()
        {
            _board = new BoardModel(5, 7, 10);
            _rules = new MergeRules(false);
        }

        private void Put(int cell, int level) => Assert.IsTrue(_board.Apply(new SpawnCommand(cell, level)));

        [Test]
        public void Move_ToEmpty_TransfersFruit()
        {
            Put(0, 2);

            Assert.IsTrue(_board.Apply(new MoveCommand(0, 20)));

            Assert.IsTrue(_board[0].IsEmpty);
            Assert.AreEqual(2, _board[20].Level);
            var e = _board.Events[0];
            Assert.AreEqual(BoardEventType.Moved, e.Type);
            Assert.AreEqual((0, 20, 2), (e.From, e.To, e.Level));
        }

        [Test]
        public void Move_Invalid()
        {
            Put(0, 2);
            Put(1, 3);

            Assert.IsFalse(_board.Apply(new MoveCommand(0, 1)), "на занятую");
            Assert.IsFalse(_board.Apply(new MoveCommand(5, 6)), "из пустой");
            Assert.IsFalse(_board.Apply(new MoveCommand(0, 0)), "на себя");
            Assert.IsFalse(_board.Apply(new MoveCommand(0, 99)), "за поле");
        }

        [Test]
        public void Swap_DifferentFruits_ExchangesThem()
        {
            Put(0, 2);
            Put(30, 5);

            Assert.IsTrue(_board.Apply(new SwapCommand(0, 30)));

            Assert.AreEqual(5, _board[0].Level);
            Assert.AreEqual(2, _board[30].Level);
            var e = _board.Events[0];
            Assert.AreEqual(BoardEventType.Swapped, e.Type);
            Assert.AreEqual((2, 5), (e.Level, e.OtherLevel));
        }

        [Test]
        public void Swap_SameLevelOrEmpty_IsRejected()
        {
            Put(0, 2);
            Put(1, 2);

            Assert.IsFalse(_board.Apply(new SwapCommand(0, 1)), "одинаковые сливаются, а не меняются");
            Assert.IsFalse(_board.Apply(new SwapCommand(0, 2)), "с пустой — это перенос");
        }

        [Test]
        public void Merge_TwoCherries_GiveStrawberry()
        {
            Put(0, 1);
            Put(17, 1);

            Assert.IsTrue(_board.Apply(new MergeCommand(0, 17, _rules)));

            Assert.IsTrue(_board[0].IsEmpty);
            Assert.AreEqual(2, _board[17].Level);
            var e = _board.Events[0];
            Assert.AreEqual(BoardEventType.Merged, e.Type);
            Assert.AreEqual((0, 17, 2, 1), (e.From, e.To, e.Level, e.OtherLevel));
            Assert.AreEqual(1, _board.Events.Count);
        }

        [Test]
        public void Merge_DifferentLevels_IsRejected()
        {
            Put(0, 1);
            Put(1, 2);

            Assert.IsFalse(_board.Apply(new MergeCommand(0, 1, _rules)));
            Assert.IsFalse(_board.Apply(new MergeCommand(0, 0, _rules)));
            Assert.IsFalse(_board.Apply(new MergeCommand(0, 5, _rules)), "с пустой");
            Assert.IsFalse(_board.Apply(new MergeCommand(0, 1, null)), "без правил");
        }

        [Test]
        public void Merge_DoesNotNeedAdjacency()
        {
            Put(0, 4);
            Put(34, 4);

            Assert.IsTrue(_board.Apply(new MergeCommand(34, 0, _rules)));
            Assert.AreEqual(5, _board[0].Level);
        }

        [Test]
        public void Merge_TwoWatermelons_Explode()
        {
            Put(10, 10);
            Put(11, 10);

            Assert.IsTrue(_board.Apply(new MergeCommand(10, 11, _rules)));

            Assert.IsTrue(_board[10].IsEmpty);
            Assert.IsTrue(_board[11].IsEmpty);
            Assert.AreEqual(BoardEventType.TopMerged, _board.Events[0].Type);
            Assert.AreEqual(10, _board.Events[0].Level);
        }

        [Test]
        public void Juicy_Off_IgnoresThirdNeighbor()
        {
            Put(0, 3);
            Put(12, 3);
            Put(17, 3); // сосед цели 12 сверху

            _board.Apply(new MergeCommand(0, 12, _rules));

            Assert.AreEqual(3, _board[17].Level);
            Assert.AreEqual(1, _board.Events.Count);
        }

        [Test]
        public void Juicy_On_AbsorbsFirstNeighborInFixedOrder()
        {
            var juicy = new MergeRules(true);
            Put(0, 3);
            Put(12, 3);
            Put(13, 3); // справа от цели
            Put(17, 3); // сверху — проверяется первым

            Assert.IsTrue(_board.Apply(new MergeCommand(0, 12, juicy)));

            Assert.AreEqual(4, _board[12].Level);
            Assert.IsTrue(_board[17].IsEmpty, "поглощён верхний сосед");
            Assert.AreEqual(3, _board[13].Level, "правый остался");
            Assert.AreEqual(2, _board.Events.Count);
            Assert.AreEqual(BoardEventType.Absorbed, _board.Events[1].Type);
            Assert.AreEqual((17, 12), (_board.Events[1].From, _board.Events[1].To));
        }

        [Test]
        public void Juicy_SourceNeighborIsNotAbsorbedTwice()
        {
            var juicy = new MergeRules(true);
            Put(7, 2);
            Put(12, 2); // источник — сосед цели снизу

            Assert.IsTrue(_board.Apply(new MergeCommand(12, 7, juicy)));

            Assert.AreEqual(1, _board.Events.Count, "третьего фрукта нет");
            Assert.AreEqual(3, _board[7].Level);
        }

        [Test]
        public void CanApply_DoesNotChangeBoard()
        {
            Put(0, 1);
            Put(1, 1);

            Assert.IsTrue(_board.CanApply(new MergeCommand(0, 1, _rules)));
            Assert.AreEqual(1, _board[0].Level);
            Assert.AreEqual(1, _board[1].Level);
        }
    }
}
