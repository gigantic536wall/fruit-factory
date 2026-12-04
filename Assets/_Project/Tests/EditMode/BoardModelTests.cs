using System.Collections.Generic;
using FruitFactory.Gameplay.Board;
using FruitFactory.Gameplay.Commands;
using NUnit.Framework;

namespace FruitFactory.Tests.EditMode
{
    public class BoardModelTests
    {
        private BoardModel _board;

        [SetUp]
        public void SetUp() => _board = new BoardModel(5, 7, 10);

        [Test]
        public void NewBoard_IsEmpty_5x7()
        {
            Assert.AreEqual(35, _board.Count);
            Assert.AreEqual(35, _board.CountEmpty());
            Assert.AreEqual(0, _board.CountFruits());
        }

        [Test]
        public void Indexing_IsRowMajorFromBottomLeft()
        {
            Assert.AreEqual(0, _board.Index(0, 0));
            Assert.AreEqual(4, _board.Index(4, 0));
            Assert.AreEqual(5, _board.Index(0, 1));
            Assert.AreEqual(34, _board.Index(4, 6));
            Assert.AreEqual(3, _board.X(13));
            Assert.AreEqual(2, _board.Y(13));
        }

        [Test]
        public void Neighbors_AreOrthogonalOnly_AndDoNotWrap()
        {
            Assert.IsTrue(_board.AreNeighbors(0, 1));
            Assert.IsTrue(_board.AreNeighbors(0, 5));
            Assert.IsFalse(_board.AreNeighbors(0, 6), "диагональ");
            Assert.IsFalse(_board.AreNeighbors(4, 5), "конец ряда и начало следующего");
            Assert.IsFalse(_board.AreNeighbors(0, 0));
        }

        [Test]
        public void Apply_Valid_ChangesCell_FillsEvents_RaisesChangedOnce()
        {
            var changed = 0;
            _board.Changed += _ => changed++;

            Assert.IsTrue(_board.Apply(new SpawnCommand(7, 3)));

            Assert.AreEqual(Cell.Fruit(3).Level, _board[7].Level);
            Assert.IsTrue(_board[7].IsFruit);
            Assert.AreEqual(1, changed);
            Assert.AreEqual(1, _board.Events.Count);
            Assert.AreEqual(BoardEventType.Spawned, _board.Events[0].Type);
            Assert.AreEqual(7, _board.Events[0].To);
        }

        [Test]
        public void Apply_Invalid_ChangesNothing_NoEvent()
        {
            _board.Apply(new SpawnCommand(7, 3));
            var changed = 0;
            _board.Changed += _ => changed++;

            Assert.IsFalse(_board.Apply(new SpawnCommand(7, 1)), "клетка занята");
            Assert.IsFalse(_board.Apply(new SpawnCommand(35, 1)), "вне поля");
            Assert.IsFalse(_board.Apply(new SpawnCommand(8, 0)), "ступень 0");
            Assert.IsFalse(_board.Apply(new SpawnCommand(8, 11)), "выше цепочки");

            Assert.AreEqual(0, changed);
            Assert.AreEqual(3, _board[7].Level);
            Assert.AreEqual(1, _board.CountFruits());
        }

        [Test]
        public void Events_AreClearedBeforeEachCommand()
        {
            _board.Apply(new SpawnCommand(0, 1));
            _board.Apply(new SpawnCommand(1, 1));

            Assert.AreEqual(1, _board.Events.Count);
            Assert.AreEqual(1, _board.Events[0].To);
        }

        [Test]
        public void Snapshot_RoundTrip()
        {
            _board.Apply(new SpawnCommand(0, 1));
            _board.Apply(new SpawnCommand(12, 7));
            _board.Apply(new SpawnCommand(34, 10));
            var snapshot = _board.ToSnapshot();

            var restored = new BoardModel(5, 7, 10);
            var events = new List<BoardEventType>();
            restored.Changed += b => events.Add(b.Events[0].Type);

            Assert.IsTrue(restored.Restore(snapshot));
            for (var i = 0; i < 35; i++)
                Assert.AreEqual(BoardSnapshot.Encode(_board[i]), BoardSnapshot.Encode(restored[i]), $"клетка {i}");
            CollectionAssert.AreEqual(new[] { BoardEventType.Reset }, events);
        }

        [Test]
        public void Snapshot_EncodesBoxesWithHiddenFruit()
        {
            Assert.AreEqual(0, BoardSnapshot.Encode(Cell.Empty));
            Assert.AreEqual(4, BoardSnapshot.Encode(Cell.Fruit(4)));
            Assert.AreEqual(100, BoardSnapshot.Encode(Cell.Box()));
            Assert.AreEqual(102, BoardSnapshot.Encode(Cell.Box(2)));

            Assert.IsTrue(BoardSnapshot.TryDecode(102, 10, out var box));
            Assert.IsTrue(box.IsBox);
            Assert.AreEqual(2, box.Level);
            Assert.IsFalse(BoardSnapshot.TryDecode(11, 10, out _));
            Assert.IsFalse(BoardSnapshot.TryDecode(-1, 10, out _));
        }

        [Test]
        public void Snapshot_IsSmallerThan1KB_AsJson()
        {
            for (var i = 0; i < 35; i++)
                _board.Apply(new SpawnCommand(i, 1 + i % 10));

            var json = UnityEngine.JsonUtility.ToJson(_board.ToSnapshot());

            Assert.Less(System.Text.Encoding.UTF8.GetByteCount(json), 1024);
        }

        [Test]
        public void Restore_Rejects_WrongSizeOrBadCodes_AndKeepsBoard()
        {
            _board.Apply(new SpawnCommand(3, 2));

            Assert.IsFalse(_board.Restore(null));
            Assert.IsFalse(_board.Restore(new BoardSnapshot { columns = 4, rows = 7, cells = new int[28] }));
            var bad = _board.ToSnapshot();
            bad.cells[5] = 55;
            Assert.IsFalse(_board.Restore(bad));

            Assert.AreEqual(2, _board[3].Level);
        }
    }
}
