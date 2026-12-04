using System.Collections.Generic;
using FruitFactory.Gameplay.Board;
using FruitFactory.Gameplay.Collection;
using FruitFactory.Gameplay.Commands;
using FruitFactory.Gameplay.Data;
using FruitFactory.Gameplay.Economy;
using FruitFactory.Gameplay.Factory;
using FruitFactory.Gameplay.Save;
using NUnit.Framework;
using UnityEngine;

namespace FruitFactory.Tests.EditMode
{
    public class FactoryTests
    {
        private readonly List<Object> _created = new List<Object>();
        private GameProgress _progress;
        private EconomyService _economy;
        private FactoryConfig _factoryConfig;
        private CrateConfig _crate;
        private EconomyConfig _economyConfig;

        [SetUp]
        public void SetUp()
        {
            _progress = new GameProgress();
            _economy = new EconomyService(_progress);
            _crate = Make<CrateConfig>();
            _economyConfig = Make<EconomyConfig>();
            _factoryConfig = Make<FactoryConfig>();
            _factoryConfig.stations = new[]
            {
                Station("garden",
                    new[] { E(StationEffectKind.CrateP2, 0.25f) },
                    new[] { E(StationEffectKind.CrateP2, 0.30f) },
                    new[] { E(StationEffectKind.CrateP2, 0.30f), E(StationEffectKind.CrateP3, 0.05f) }),
                Station("store",
                    new[] { E(StationEffectKind.StartMoves, 1) },
                    new[] { E(StationEffectKind.StartMoves, 2) },
                    new[] { E(StationEffectKind.StartMoves, 3) }),
                Station("juice",
                    new[] { E(StationEffectKind.RecipeTier, 1) },
                    new[] { E(StationEffectKind.RecipeTier, 2) },
                    new[] { E(StationEffectKind.RecipeTier, 3) }),
                Station("shop",
                    new[] { E(StationEffectKind.OrderBonus, 0.1f) },
                    new[] { E(StationEffectKind.OrderBonus, 0.2f) },
                    new[] { E(StationEffectKind.OrderBonus, 0.3f) }),
            };
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _created)
                Object.DestroyImmediate(o);
            _created.Clear();
        }

        [Test]
        public void Economy_AddSpend_TracksTotal()
        {
            var events = new List<int>();
            _economy.CoinsChanged += events.Add;

            _economy.Add(100);
            Assert.IsFalse(_economy.TrySpend(150));
            Assert.IsTrue(_economy.TrySpend(30));
            _economy.Add(0);
            _economy.Add(-5);

            Assert.AreEqual(70, _economy.Coins);
            Assert.AreEqual(100, _economy.TotalEarned, "траты не уменьшают заработанное");
            CollectionAssert.AreEqual(new[] { 100, 70 }, events);
        }

        [Test]
        public void Factory_NoUpgrades_GivesBaseEffects()
        {
            var factory = new FactoryService(_factoryConfig, _crate, _economy, _progress);

            Assert.AreEqual(_crate.p2Base, factory.Effects.CrateP2);
            Assert.AreEqual(0, factory.Effects.ExtraMoves);
            Assert.AreEqual(0, factory.Effects.RecipeTier);
            Assert.AreEqual(50, factory.NextPrice);
        }

        [Test]
        public void Factory_PriceDependsOnPurchaseNumber_NotStation()
        {
            var factory = new FactoryService(_factoryConfig, _crate, _economy, _progress);
            _economy.Add(10000);

            Assert.IsTrue(factory.TryUpgrade(3));
            Assert.AreEqual(9950, _economy.Coins);
            Assert.AreEqual(120, factory.NextPrice);
            Assert.IsTrue(factory.TryUpgrade(0));
            Assert.AreEqual(9830, _economy.Coins);
            Assert.AreEqual(280, factory.NextPrice);
        }

        [Test]
        public void Factory_CannotUpgradeWithoutCoins_OrAboveMax()
        {
            var factory = new FactoryService(_factoryConfig, _crate, _economy, _progress);
            _economy.Add(49);
            Assert.IsFalse(factory.TryUpgrade(0));
            Assert.AreEqual(0, factory.LevelOf(0));

            _economy.Add(100000);
            for (var i = 0; i < 3; i++)
                Assert.IsTrue(factory.TryUpgrade(0));
            Assert.IsFalse(factory.TryUpgrade(0), "выше 3-го уровня нельзя");
        }

        [Test]
        public void Factory_AllTwelvePurchases_SpendExactlyThePriceTable()
        {
            var factory = new FactoryService(_factoryConfig, _crate, _economy, _progress);
            _economy.Add(20000);
            var upgraded = new List<(int, int)>();
            factory.Upgraded += (s, l) => upgraded.Add((s, l));

            for (var n = 0; n < 12; n++)
                Assert.IsTrue(factory.TryUpgrade(n % 4), $"покупка {n + 1}");

            Assert.AreEqual(-1, factory.NextPrice);
            Assert.AreEqual(20000 - 18630, _economy.Coins, "сумма цен 50 … 3400");
            Assert.AreEqual(12, upgraded.Count);
        }

        [Test]
        public void Factory_EffectsFollowTable()
        {
            var factory = new FactoryService(_factoryConfig, _crate, _economy, _progress);
            _economy.Add(20000);
            for (var n = 0; n < 12; n++)
                factory.TryUpgrade(n % 4);

            var e = factory.Effects;
            Assert.AreEqual(0.30f, e.CrateP2, 1e-6f);
            Assert.AreEqual(0.05f, e.CrateP3, 1e-6f);
            Assert.AreEqual(3, e.ExtraMoves);
            Assert.AreEqual(3, e.RecipeTier);
            Assert.AreEqual(0.3f, e.OrderBonus, 1e-6f);

            var garden1 = FactoryService.Compute(_factoryConfig, _crate, new[] { 1, 0, 0, 0 });
            Assert.AreEqual(0.25f, garden1.CrateP2, 1e-6f);
            Assert.AreEqual(0f, garden1.CrateP3);
        }

        [Test]
        public void Collection_FirstFruitOfKind_PaysOnce()
        {
            var collection = new CollectionService(_progress, _economy, _economyConfig, 10);
            var board = new BoardModel(5, 7, 10);
            collection.Attach(board);
            var discovered = new List<(int, int)>();
            collection.Discovered += (l, b) => discovered.Add((l, b));

            board.Apply(new SpawnCommand(0, 1));
            board.Apply(new SpawnCommand(1, 1));
            board.Apply(new MergeCommand(0, 1, new MergeRules(false)));
            board.Apply(new SpawnCommand(2, 2));

            CollectionAssert.AreEqual(new[] { (1, 10), (2, 20) }, discovered);
            Assert.AreEqual(30, _economy.Coins);
            Assert.IsTrue(collection.IsDiscovered(2));
            Assert.AreEqual(2, collection.CountDiscovered());
            collection.Detach(board);
        }

        [Test]
        public void Collection_StartLayoutRestore_DoesNotDiscover()
        {
            var collection = new CollectionService(_progress, _economy, _economyConfig, 10);
            var board = new BoardModel(5, 7, 10);
            collection.Attach(board);
            var cells = new int[35];
            cells[10] = 5;

            board.Restore(new BoardSnapshot { columns = 5, rows = 7, cells = cells });

            Assert.AreEqual(0, collection.CountDiscovered());
        }

        private static StationData.Effect E(StationEffectKind kind, float value) =>
            new StationData.Effect { kind = kind, value = value };

        private StationData Station(string id, params StationData.Effect[][] tiers)
        {
            var station = Make<StationData>();
            station.id = id;
            station.tiers = new StationData.Tier[tiers.Length];
            for (var i = 0; i < tiers.Length; i++)
                station.tiers[i] = new StationData.Tier { effects = tiers[i] };
            return station;
        }

        private T Make<T>() where T : ScriptableObject
        {
            var so = ScriptableObject.CreateInstance<T>();
            _created.Add(so);
            return so;
        }
    }
}
