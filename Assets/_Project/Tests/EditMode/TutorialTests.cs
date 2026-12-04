using System.Collections.Generic;
using FruitFactory.Gameplay.Board;
using FruitFactory.Gameplay.Crate;
using FruitFactory.Gameplay.Data;
using FruitFactory.Gameplay.Level;
using FruitFactory.Gameplay.Moves;
using FruitFactory.Gameplay.Orders;
using FruitFactory.Gameplay.Recipes;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace FruitFactory.Tests.EditMode
{
    /// <summary>Обучающие уровни 1–5: данные корректны, раскладка и заказы берутся из них, а не из seed.</summary>
    public class TutorialTests
    {
        private const string ConfigPath = "Assets/_Project/Data/Config/GameConfig.asset";

        private TestData _data;
        private TutorialLevelData _tutorial;

        [SetUp]
        public void SetUp()
        {
            _data = new TestData();
            _tutorial = ScriptableObject.CreateInstance<TutorialLevelData>();
            _tutorial.level = 1;
            _tutorial.moves = 9;
            _tutorial.orders = new[] { 3, 4 };
            _tutorial.layout = new[] { ".....", ".....", ".....", "..3..", ".....", ".22.#", "....." };
            _tutorial.hints = new[] { TutorialHint.Merge };
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_tutorial);
            _data.Dispose();
        }

        [Test]
        public void ProjectTutorials_AreLevels1To5_Valid_WithFreeTopAndBottomRows()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            var levels = new HashSet<int>();
            foreach (var tutorial in config.Tutorials)
            {
                Assert.IsNotNull(tutorial);
                Assert.IsTrue(levels.Add(tutorial.level), "Уровень повторяется: " + tutorial.level);
                Assert.IsEmpty(tutorial.Validate(config.Board.Columns, config.Board.Rows, config.Chain.MaxLevel));
                // Верхний ряд — под плашку подсказки, нижний — у ящика, как в StartLayoutBuilder.
                Assert.IsTrue(tutorial.layout[0].Trim('.').Length == 0, tutorial.name + ": верхний ряд занят");
                Assert.IsTrue(tutorial.layout[tutorial.layout.Length - 1].Trim('.').Length == 0,
                    tutorial.name + ": нижний ряд занят");
            }

            CollectionAssert.AreEquivalent(new[] { 1, 2, 3, 4, 5 }, levels);
        }

        [Test]
        public void BuildLayout_ReadsRowsTopToBottom()
        {
            var snapshot = _tutorial.BuildLayout(5, 7, 10, out var error);

            Assert.IsNull(error);
            Assert.AreEqual(3, snapshot.cells[3 * 5 + 2]);
            Assert.AreEqual(2, snapshot.cells[1 * 5 + 1]);
            Assert.AreEqual(2, snapshot.cells[1 * 5 + 2]);
            Assert.AreEqual(BoardSnapshot.BoxBase, snapshot.cells[1 * 5 + 4]);
            Assert.AreEqual(0, snapshot.cells[0]);
        }

        [Test]
        public void BuildLayout_RejectsWrongSizeAndUnknownCells()
        {
            _tutorial.layout = new[] { "....." };
            Assert.IsNull(_tutorial.BuildLayout(5, 7, 10, out var error));
            Assert.IsNotNull(error);

            _tutorial.layout = new[] { ".....", ".....", ".....", "..x..", ".....", ".....", "....." };
            Assert.IsNull(_tutorial.BuildLayout(5, 7, 10, out error));
            Assert.IsNotNull(error);
        }

        [Test]
        public void LevelFactory_TutorialOverridesMovesOrdersAndBoxes()
        {
            var factory = new LevelFactory(_data.Curve, new[] { _tutorial });

            var first = factory.Create(1, 1);
            var second = factory.Create(2, 1);

            Assert.AreSame(_tutorial, first.Tutorial);
            Assert.AreEqual(9, first.Moves);
            Assert.AreEqual(2, first.Orders);
            Assert.AreEqual(0, first.Boxes);
            Assert.IsNull(second.Tutorial);
            Assert.AreEqual(_data.Curve.rows[1].moves, second.Moves);
        }

        [Test]
        public void LevelController_TutorialLevel_UsesLayoutAndFixedOrders_OnEveryAttempt()
        {
            var board = new BoardModel(5, 7, 10);
            var moves = new MoveCounter();
            var orders = new OrderService(new OrderGenerator(new RecipeBook(_data.Recipes), _data.Chain, _data.Rules), 3);
            var level = new LevelController(board, new MergeRules(false), moves, new CrateService(board, _data.Crate, moves),
                new LevelFactory(_data.Curve, new[] { _tutorial }), orders, _data.Rules);

            for (var attempt = 1; attempt <= 2; attempt++)
            {
                level.StartLevel(1, attempt);

                Assert.AreEqual(3, board.CountFruits());
                Assert.AreEqual(CellKind.Box, board.Get(4, 1).Kind);
                Assert.AreEqual(Cell.Fruit(3), board.Get(2, 3));
                Assert.AreEqual(9, moves.Left);
                Assert.AreEqual(2, orders.Total);
                Assert.AreEqual(3, orders.Slots[0].LevelAt(0));
                Assert.AreEqual(4, orders.Slots[1].LevelAt(0));
                Assert.IsNull(orders.Slots[2]);
            }
        }
    }
}
