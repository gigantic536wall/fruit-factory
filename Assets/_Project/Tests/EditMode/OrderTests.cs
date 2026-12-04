using System.Collections.Generic;
using FruitFactory.Core.Random;
using FruitFactory.Gameplay.Board;
using FruitFactory.Gameplay.Commands;
using FruitFactory.Gameplay.Level;
using FruitFactory.Gameplay.Orders;
using FruitFactory.Gameplay.Recipes;
using NUnit.Framework;

namespace FruitFactory.Tests.EditMode
{
    public class OrderTests
    {
        private TestData _data;
        private RecipeBook _book;
        private OrderGenerator _generator;

        [SetUp]
        public void SetUp()
        {
            _data = new TestData();
            _book = new RecipeBook(_data.Recipes);
            _generator = new OrderGenerator(_book, _data.Chain, _data.Rules);
        }

        [TearDown]
        public void TearDown() => _data.Dispose();

        private static LevelSetup Setup(int min, int max, int orders = 6) =>
            new LevelSetup { Level = 1, Attempt = 1, OrderMinLevel = min, OrderMaxLevel = max, Orders = orders };

        [Test]
        public void RecipeBook_UnlocksByTier()
        {
            Assert.AreEqual(0, _book.CountUnlocked(0));
            Assert.AreEqual(2, _book.CountUnlocked(1));
            Assert.AreEqual(4, _book.CountUnlocked(2));
            Assert.AreEqual(6, _book.CountUnlocked(3));
        }

        [Test]
        public void RecipeBook_PicksOnlyFittingRecipes()
        {
            var rng = new SeededRandom(1);
            for (var i = 0; i < 200; i++)
            {
                var recipe = _book.PickFitting(3, 2, 5, rng);
                Assert.IsNotNull(recipe);
                Assert.That(recipe.id == "mors" || recipe.id == "citrus", recipe.id);
            }

            Assert.IsNull(_book.PickFitting(3, 8, 9, rng));
        }

        [Test]
        public void Singles_StayInsideBand()
        {
            var rng = new SeededRandom(2);
            var active = new List<Order>();
            for (var i = 0; i < 500; i++)
            {
                var order = _generator.Next(Setup(3, 5), active, 0, 0f, 0f, rng);
                Assert.IsFalse(order.IsRecipe);
                Assert.That(order.LevelAt(0), Is.InRange(3, 5));
            }
        }

        [Test]
        public void NoThreeSameOrders()
        {
            var rng = new SeededRandom(3);
            var setup = Setup(3, 4);
            for (var round = 0; round < 300; round++)
            {
                var active = new List<Order>
                {
                    Order.Single(1, 4, 10),
                    Order.Single(2, 4, 10),
                };
                var order = _generator.Next(setup, active, 0, 0f, 0f, rng);
                Assert.AreNotEqual(4, order.LevelAt(0), "третий заказ на ту же ступень");
            }
        }

        [Test]
        public void RecipeShare_IsRespected_AndRecipesFitBand()
        {
            var rng = new SeededRandom(4);
            var recipes = 0;
            const int count = 4000;
            for (var i = 0; i < count; i++)
            {
                var order = _generator.Next(Setup(4, 6), new List<Order>(), 3, 0.35f, 0f, rng);
                if (!order.IsRecipe)
                    continue;
                recipes++;
                Assert.That(order.LevelAt(0), Is.InRange(3, 6));
                Assert.That(order.LevelAt(1), Is.InRange(3, 6));
            }

            Assert.AreEqual(0.35, recipes / (double)count, 0.03);
        }

        [Test]
        public void SameSeed_SameOrders()
        {
            var a = Sequence(77);
            var b = Sequence(77);

            CollectionAssert.AreEqual(a, b);
            CollectionAssert.AreNotEqual(a, Sequence(78));
        }

        private List<string> Sequence(ulong seed)
        {
            var generator = new OrderGenerator(_book, _data.Chain, _data.Rules);
            var rng = new SeededRandom(seed);
            var result = new List<string>();
            for (var i = 0; i < 30; i++)
            {
                var o = generator.Next(Setup(3, 6), new List<Order>(), 2, 0.3f, 0f, rng);
                result.Add(o.IsRecipe ? o.Recipe.id : o.LevelAt(0).ToString());
            }

            return result;
        }

        [Test]
        public void Rewards_FollowPlanPrices()
        {
            Assert.AreEqual(5, OrderReward.Compute(_data.Chain, 3, 0, 1.5f, 0f), "слива");
            Assert.AreEqual(80, OrderReward.Compute(_data.Chain, 7, 0, 1.5f, 0f), "груша");
            Assert.AreEqual(12, OrderReward.Compute(_data.Chain, 2, 3, 1.5f, 0f), "морс: (3 + 5) × 1,5");
            Assert.AreEqual(74, OrderReward.Compute(_data.Chain, 6, 3, 1.5f, 0.1f), "компот с Витриной: (40 + 5) × 1,5 × 1,1 = 74,25");
        }

        [Test]
        public void Service_FillsSlots_RefillsUntilTotal_AndCountsCompleted()
        {
            var service = new OrderService(_generator, 3);
            var completed = new List<int>();
            service.OrderCompleted += (slot, order) => completed.Add(slot);
            service.Start(Setup(3, 3, orders: 4), new SeededRandom(5), 0, 0f, 0f);

            Assert.AreEqual(3, service.Issued);
            Assert.IsTrue(service.CanDeliver(0, 3));
            Assert.IsFalse(service.CanDeliver(0, 4));

            Assert.IsTrue(service.Deliver(0, 3));
            Assert.AreEqual(4, service.Issued, "на место закрытого пришёл новый");
            Assert.IsNotNull(service.Slots[0]);

            Assert.IsTrue(service.Deliver(1, 3));
            Assert.IsNull(service.Slots[1], "больше заказов не выдаётся");
            Assert.IsTrue(service.Deliver(2, 3));
            Assert.IsTrue(service.Deliver(0, 3));

            Assert.IsTrue(service.AllDone);
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 0 }, completed);
        }

        [Test]
        public void Service_RecipeIsDeliveredInParts()
        {
            var service = new OrderService(_generator, 1);
            service.Start(Setup(4, 5, orders: 1), new SeededRandom(6), 1, 1f, 0f);
            var order = service.Slots[0];
            Assert.IsTrue(order.IsRecipe, "доля рецептов 100 %");

            Assert.IsTrue(service.Deliver(0, order.LevelAt(1)));
            Assert.IsFalse(order.IsComplete);
            Assert.IsTrue(order.IsDone(1));
            Assert.IsFalse(service.CanDeliver(0, order.LevelAt(1)), "вторую такую же часть не берут");

            Assert.IsTrue(service.Deliver(0, order.LevelAt(0)));
            Assert.IsTrue(service.AllDone);
        }

        [Test]
        public void DeliverCommand_FreesCell_AndReportsSlot()
        {
            var board = new BoardModel(5, 7, 10);
            board.Apply(new SpawnCommand(12, 4));

            Assert.IsFalse(board.Apply(new DeliverCommand(13, 0)), "пустая клетка");
            Assert.IsTrue(board.Apply(new DeliverCommand(12, 2)));

            Assert.IsTrue(board[12].IsEmpty);
            var e = board.Events[0];
            Assert.AreEqual(BoardEventType.Delivered, e.Type);
            Assert.AreEqual((12, 2, 4), (e.From, e.To, e.Level));
        }
    }
}
