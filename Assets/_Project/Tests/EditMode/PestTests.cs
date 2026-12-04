using FruitFactory.Gameplay.Board;
using FruitFactory.Gameplay.Commands;
using FruitFactory.Gameplay.Cosmetics;
using FruitFactory.Gameplay.Crate;
using FruitFactory.Gameplay.Data;
using FruitFactory.Gameplay.Economy;
using FruitFactory.Gameplay.Level;
using FruitFactory.Gameplay.Moves;
using FruitFactory.Gameplay.Orders;
using FruitFactory.Gameplay.Pests;
using FruitFactory.Gameplay.Recipes;
using FruitFactory.Gameplay.Save;
using NUnit.Framework;
using UnityEngine;

namespace FruitFactory.Tests.EditMode
{
    /// <summary>Червяки: ползут к ближайшему фрукту, едят N ходов, сбиваются, если фрукт убрали; ведро; снимок; фоны.</summary>
    public class PestTests
    {
        private BoardModel _board;
        private PestService _pests;

        [SetUp]
        public void SetUp()
        {
            _board = new BoardModel(5, 7, 10);
            _pests = new PestService(_board) { EatMoves = 3 };
        }

        private void Fruit(int x, int y, int level) => _board.Apply(new SpawnCommand(_board.Index(x, y), level));

        [Test]
        public void Worm_CrawlsOneCellPerStep_ToNearestFruit_ThenEatsInThreeMoves()
        {
            Fruit(3, 0, 2);
            Fruit(0, 6, 4);
            _pests.Spawn(_board.Index(0, 0));
            var worm = _pests.Worms[0];

            _pests.Step();
            Assert.AreEqual(_board.Index(1, 0), worm.Cell, "по клетке за ход к ближнему фрукту");
            _pests.Step();
            _pests.Step();
            Assert.AreEqual(_board.Index(3, 0), worm.Cell);
            Assert.IsTrue(worm.IsEating, "дополз — начинает есть");

            _pests.Step();
            _pests.Step();
            Assert.IsTrue(_board[_board.Index(3, 0)].IsFruit, "два укуса — фрукт ещё цел");
            _pests.Step();
            Assert.IsTrue(_board[_board.Index(3, 0)].IsEmpty, "третий укус — съеден");
            Assert.IsFalse(worm.IsEating);
        }

        [Test]
        public void Worm_ResetsWhenFruitMovedAway_AndFollows()
        {
            Fruit(1, 0, 2);
            _pests.Spawn(_board.Index(0, 0));
            var worm = _pests.Worms[0];
            _pests.Step();
            Assert.IsTrue(worm.IsEating);
            _pests.Step();

            _board.Apply(new MoveCommand(_board.Index(1, 0), _board.Index(1, 3)));
            _pests.Step();

            Assert.IsFalse(worm.IsEating, "фрукт убрали из-под червяка");
            Assert.AreEqual(_board.Index(1, 1), worm.Cell, "ползёт за ним");
            Assert.IsTrue(_board[_board.Index(1, 3)].IsFruit);
        }

        [Test]
        public void TwoWorms_DoNotShareCell_AndRemoveWorks()
        {
            Fruit(2, 0, 1);
            _pests.Spawn(_board.Index(0, 0));
            _pests.Spawn(_board.Index(4, 0));
            for (var i = 0; i < 4; i++)
                _pests.Step();

            Assert.AreNotEqual(_pests.Worms[0].Cell, _pests.Worms[1].Cell);
            var id = _pests.Worms[0].Id;
            Assert.IsTrue(_pests.Remove(id));
            Assert.AreEqual(1, _pests.Count);
            Assert.IsFalse(_pests.Remove(id));
        }

        [Test]
        public void Snapshot_KeepsWorms()
        {
            Fruit(2, 2, 3);
            _pests.Spawn(_board.Index(2, 1));
            _pests.Step();
            _pests.Step();
            var snapshot = new LevelSnapshot();
            _pests.Capture(snapshot);
            var json = JsonUtility.ToJson(snapshot);

            var other = new PestService(_board) { EatMoves = 3 };
            other.Restore(JsonUtility.FromJson<LevelSnapshot>(json));

            Assert.AreEqual(1, other.Count);
            Assert.AreEqual(_pests.Worms[0].Cell, other.Worms[0].Cell);
            Assert.AreEqual(_pests.Worms[0].Bites, other.Worms[0].Bites);
            Assert.IsTrue(other.Worms[0].IsEating);
        }

        [Test]
        public void LevelController_SpawnsWorms_StepsThemOnActions_BinsWithoutStep()
        {
            using (var data = new TestData())
            {
                var config = ScriptableObject.CreateInstance<WormConfig>();
                config.bands = new[]
                {
                    new WormConfig.Band { fromLevel = 1, spawnChance = 1f, doubleChance = 0f, eatMoves = 3, maxOnBoard = 2 },
                };
                var moves = new MoveCounter();
                var orders = new OrderService(new OrderGenerator(new RecipeBook(data.Recipes), data.Chain, data.Rules), 3);
                var level = new LevelController(_board, new MergeRules(false), moves, new CrateService(_board, data.Crate, moves),
                    new LevelFactory(data.Curve, null, config), orders, data.Rules);
                level.StartLevel(1);
                level.Begin();

                level.TapCrate();
                Assert.AreEqual(1, level.Pests.Count, "червяк пришёл вместе с фруктом");
                level.TapCrate();
                level.TapCrate();
                Assert.AreEqual(2, level.Pests.Count, "не больше maxOnBoard");

                var id = level.Pests.Worms[0].Id;
                var cells = level.Pests.Worms[1].Cell;
                Assert.IsTrue(level.TryBinWorm(id));
                Assert.AreEqual(1, level.Pests.Count);
                Assert.AreEqual(cells, level.Pests.Worms[0].Cell, "ведро — не ход: другой червяк стоит");

                level.Restart();
                Assert.AreEqual(0, level.Pests.Count, "новая попытка — без червяков");
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void LevelFactory_NoWormsOnTutorialOrEarlyLevels_HarderLater()
        {
            using (var data = new TestData())
            {
                var config = ScriptableObject.CreateInstance<WormConfig>();
                config.bands = new[]
                {
                    new WormConfig.Band { fromLevel = 1, spawnChance = 0f },
                    new WormConfig.Band { fromLevel = 8, spawnChance = 0.1f, eatMoves = 3, maxOnBoard = 1 },
                    new WormConfig.Band { fromLevel = 30, spawnChance = 0.2f, eatMoves = 2, maxOnBoard = 3 },
                };
                var factory = new LevelFactory(data.Curve, null, config);

                Assert.AreEqual(0f, factory.Create(5, 1).WormChance);
                Assert.AreEqual(3, factory.Create(10, 1).WormEatMoves);
                Assert.AreEqual(2, factory.Create(40, 1).WormEatMoves, "дальше червяки едят быстрее");
                Assert.AreEqual(0f, new LevelFactory(data.Curve).Create(40, 1).WormChance, "без конфига — без червяков");
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void Backgrounds_BuyForCoins_UnlockByAds_Select()
        {
            var config = ScriptableObject.CreateInstance<BackgroundsConfig>();
            config.entries = new[]
            {
                new BackgroundsConfig.Entry { id = "a" },
                new BackgroundsConfig.Entry { id = "b", price = 100 },
                new BackgroundsConfig.Entry { id = "c", adViews = 2 },
            };
            var progress = new GameProgress();
            var economy = new EconomyService(progress);
            var backgrounds = new BackgroundService(config, progress, economy);

            Assert.IsTrue(backgrounds.IsOwned(0));
            Assert.IsFalse(backgrounds.TryBuy(1), "нет монет");
            economy.Add(150);
            Assert.IsTrue(backgrounds.TryBuy(1));
            Assert.AreEqual(50, economy.Coins);
            Assert.AreEqual(1, backgrounds.Selected, "купленный фон сразу выбран");

            var offer = new BackgroundAdOffer(backgrounds) { Target = 2 };
            Assert.IsTrue(offer.IsAvailable);
            offer.Grant();
            Assert.IsFalse(backgrounds.IsOwned(2));
            offer.Grant();
            Assert.IsTrue(backgrounds.IsOwned(2));
            Assert.IsFalse(offer.IsAvailable);

            Assert.IsTrue(backgrounds.Select(0));
            Assert.AreEqual(0, progress.background);
            Object.DestroyImmediate(config);
        }
    }
}
