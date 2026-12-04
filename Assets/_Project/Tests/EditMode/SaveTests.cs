using System;
using System.Collections.Generic;
using System.IO;
using FruitFactory.Core;
using FruitFactory.Core.Interfaces;
using FruitFactory.Gameplay.Board;
using FruitFactory.Gameplay.Collection;
using FruitFactory.Gameplay.Crate;
using FruitFactory.Gameplay.Data;
using FruitFactory.Gameplay.Economy;
using FruitFactory.Gameplay.Factory;
using FruitFactory.Gameplay.Level;
using FruitFactory.Gameplay.Moves;
using FruitFactory.Gameplay.Orders;
using FruitFactory.Gameplay.Recipes;
using FruitFactory.Gameplay.Save;
using NUnit.Framework;
using UnityEngine;

namespace FruitFactory.Tests.EditMode
{
    /// <summary>Сохранения (раздел 12): конверт с CRC32, слияние копий, санитайзер, автосохранение, снимок уровня.</summary>
    public class SaveTests
    {
        private static readonly SaveService.Limits Limits =
            new SaveService.Limits { Stations = 4, MaxStationLevel = 3, Fruits = 10, Cells = 35 };

        private sealed class MemoryStorage : ISaveStorage
        {
            public readonly Dictionary<string, string> Data = new Dictionary<string, string>();

            public string Read(string key) => Data.TryGetValue(key, out var value) ? value : null;

            public void Write(string key, string value) => Data[key] = value;

            public void Delete(string key) => Data.Remove(key);
        }

        private sealed class FakePlatform : IPlatformService
        {
            public string Cloud;
            public int CloudWrites;
            public bool LastFlush;

            public event Action<bool> PauseRequested { add { } remove { } }

            public event Action AccountChanged { add { } remove { } }

            public string LanguageCode => "ru";
            public bool IsMobile => false;
            public bool IsAuthorized => false;
            public long ServerTimeMs => 1000;

            public void NotifyGameReady() { }
            public void GameplayStart() { }
            public void GameplayStop() { }
            public void LoadCloud(Action<string> onLoaded) => onLoaded(Cloud);

            public void SaveCloud(string data, bool flush)
            {
                Cloud = data;
                LastFlush = flush;
                CloudWrites++;
            }

            public void RequestAuth(Action<bool> onDone) => onDone(false);
            public void Vibrate(int milliseconds) { }
            public void ShowInterstitial(Action onClosed) => onClosed();
            public void ShowRewarded(string rewardId, Action onRewarded, Action onClosed) { onRewarded(); onClosed(); }
        }

        private static GameProgress Progress(long earned, long counter, int level)
        {
            return new GameProgress { totalCoinsEarned = earned, coins = (int)earned, saveCounter = counter, level = level };
        }

        [Test]
        public void Envelope_RoundTrip_AndDetectsDamage()
        {
            var progress = Progress(500, 3, 7);
            progress.stationLevels[2] = 2;
            var packed = SaveEnvelope.Pack(progress);

            var restored = SaveEnvelope.Unpack(packed);

            Assert.AreEqual(7, restored.level);
            Assert.AreEqual(2, restored.stationLevels[2]);
            Assert.IsNull(SaveEnvelope.Unpack(packed.Substring(0, packed.Length / 2)), "обрезанная запись");
            Assert.IsNull(SaveEnvelope.Unpack(packed.Replace("\\\"level\\\":7", "\\\"level\\\":9")), "чужой payload");
            Assert.IsNull(SaveEnvelope.Unpack(null));
        }

        [Test]
        public void Crc32_MatchesStandardCheckValue()
        {
            Assert.AreEqual(0xCBF43926u, Crc32.Compute("123456789"));
        }

        [Test]
        public void Merge_BaseByEarnedCoins_ThenMaxAndUnion()
        {
            var local = Progress(1000, 5, 12);
            local.stationLevels = new[] { 1, 0, 0, 0 };
            local.discovered[0] = true;
            var cloud = Progress(800, 9, 14);
            cloud.stationLevels = new[] { 0, 2, 0, 0 };
            cloud.discovered[4] = true;

            var merged = SaveMerger.Merge(local, cloud);

            Assert.AreEqual(1000, merged.coins, "база — больше заработано");
            Assert.AreEqual(14, merged.level);
            CollectionAssert.AreEqual(new[] { 1, 2, 0, 0 }, merged.stationLevels);
            Assert.IsTrue(merged.discovered[0] && merged.discovered[4]);
        }

        [Test]
        public void Merge_EqualEarned_FresherCounterWins_AndSnapshotOnlyForFinalLevel()
        {
            var local = Progress(300, 2, 5);
            local.snapshot = new LevelSnapshot { level = 5, cells = new int[35] };
            var cloud = Progress(300, 4, 6);
            cloud.coins = 77;

            var merged = SaveMerger.Merge(local, cloud);

            Assert.AreEqual(77, merged.coins);
            Assert.AreEqual(6, merged.level);
            Assert.IsFalse(merged.HasSnapshot, "снимок уровня 5 устарел — итоговый уровень 6");
            Assert.IsNull(SaveMerger.Merge(null, null));
            Assert.AreEqual(5, SaveMerger.Merge(local, null).level);
        }

        [Test]
        public void Sanitize_ClampsValues_AndDropsBadSnapshot()
        {
            var progress = Progress(10, 1, 3);
            progress.coins = -5;
            progress.stationLevels = new[] { 5, -1 };
            progress.discovered = new bool[3];
            progress.snapshot = new LevelSnapshot { level = 3, cells = new int[10] };

            SaveMerger.Sanitize(progress, 4, 3, 10, 35);

            Assert.AreEqual(0, progress.coins);
            CollectionAssert.AreEqual(new[] { 3, 0, 0, 0 }, progress.stationLevels);
            Assert.AreEqual(10, progress.discovered.Length);
            Assert.IsFalse(progress.HasSnapshot);
        }

        [Test]
        public void Migrate_NewerSaveThanGame_LoadsButForbidsCloud()
        {
            var progress = new GameProgress { version = GameProgress.CurrentVersion + 1 };

            Assert.IsFalse(SaveMerger.Migrate(progress, SaveMerger.Migrations));
            Assert.IsTrue(SaveMerger.Migrate(new GameProgress(), SaveMerger.Migrations));
        }

        [Test]
        public void Fixture_SaveV1_Loads()
        {
            var json = File.ReadAllText("Assets/_Project/Tests/EditMode/Fixtures/save_v1.json");

            var progress = SaveEnvelope.Unpack(json);

            Assert.IsNotNull(progress, "CRC фикстуры");
            Assert.IsTrue(SaveMerger.Migrate(progress, SaveMerger.Migrations));
            SaveMerger.Sanitize(progress, 4, 3, 10, 35);
            Assert.AreEqual(GameProgress.CurrentVersion, progress.version);
            Assert.AreEqual(8, progress.level);
            Assert.AreEqual(250, progress.coins);
            CollectionAssert.AreEqual(new[] { 1, 1, 0, 0 }, progress.stationLevels);
            Assert.IsTrue(progress.HasSnapshot);
            Assert.AreEqual(35, progress.snapshot.cells.Length);
        }

        [Test]
        public void Load_CorruptMain_FallsBackToBackup_ThenMergesCloud()
        {
            var local = new MemoryStorage();
            local.Write(SaveService.MainKey, "{broken");
            local.Write(SaveService.BackupKey, SaveEnvelope.Pack(Progress(400, 3, 9)));
            var platform = new FakePlatform { Cloud = SaveEnvelope.Pack(Progress(100, 8, 11)) };
            GameProgress loaded = null;

            new SaveService(local, platform).Load(Limits, p => loaded = p);

            Assert.AreEqual(400, loaded.coins, "база — резервная копия, где больше заработано");
            Assert.AreEqual(11, loaded.level, "уровень — максимум из облака");
        }

        [Test]
        public void Load_NothingSaved_StartsNewGame()
        {
            GameProgress loaded = null;

            new SaveService(new MemoryStorage(), new FakePlatform()).Load(Limits, p => loaded = p);

            Assert.AreEqual(1, loaded.level);
            Assert.AreEqual(0, loaded.coins);
        }

        [Test]
        public void Autosave_LocalOncePerSecond_CloudThrottled_FlushWritesAll()
        {
            var world = new World();
            var local = new MemoryStorage();
            var platform = new FakePlatform();
            var save = new SaveService(local, platform);
            world.Watch(save);

            world.Level.StartLevel(1);
            world.Level.Begin();
            save.Tick(0.01f);
            var first = save.LocalWrites;
            world.Level.TapCrate();
            save.Tick(0.5f);
            Assert.AreEqual(first, save.LocalWrites, "чаще раза в секунду не пишем");
            save.Tick(0.6f);
            Assert.AreEqual(first + 1, save.LocalWrites);
            Assert.IsTrue(SaveEnvelope.Unpack(local.Read(SaveService.MainKey)).HasSnapshot);

            save.SaveImportant();
            var cloud = platform.CloudWrites;
            save.SaveImportant();
            Assert.AreEqual(cloud, platform.CloudWrites, "облако не чаще раза в 15 с");
            save.Tick(15f);
            Assert.AreEqual(cloud + 1, platform.CloudWrites, "отложенная важная запись уходит после 15 с");

            world.Pause.Pause(PauseReason.Ad);
            Assert.AreEqual(cloud + 2, platform.CloudWrites, "пауза — flush");
            Assert.IsTrue(platform.LastFlush);
            world.Dispose();
        }

        [Test]
        public void Snapshot_RoundTrip_RestoresBoardMovesOrdersAndRandom()
        {
            var a = new World();
            a.Level.StartLevel(3);
            a.Level.Begin();
            for (var i = 0; i < 4; i++)
                a.Level.TapCrate();
            a.Level.ExtraMovesTaken = 1;
            var snapshot = JsonUtility.FromJson<LevelSnapshot>(JsonUtility.ToJson(a.Level.Capture()));

            var b = new World();
            Assert.IsTrue(b.Level.Restore(snapshot));

            Assert.AreEqual(LevelState.Playing, b.Level.State);
            CollectionAssert.AreEqual(a.Board.ToSnapshot().cells, b.Board.ToSnapshot().cells);
            Assert.AreEqual(a.Moves.Left, b.Moves.Left);
            Assert.AreEqual(1, b.Level.ExtraMovesTaken);
            for (var slot = 0; slot < a.Orders.SlotCount; slot++)
                Assert.AreEqual(a.Orders.Slots[slot]?.LevelAt(0), b.Orders.Slots[slot]?.LevelAt(0));

            // Тот же генератор: следующий тап кладёт тот же фрукт в ту же клетку.
            a.Level.TapCrate();
            b.Level.TapCrate();
            CollectionAssert.AreEqual(a.Board.ToSnapshot().cells, b.Board.ToSnapshot().cells);
            a.Dispose();
            b.Dispose();
        }

        [Test]
        public void Snapshot_KeptInMenu_AndBadSnapshotRejected()
        {
            var world = new World();
            world.Progress.level = 2;
            world.Level.StartLevel(2);
            world.Level.Begin();
            world.Level.WriteSnapshot(world.Progress);
            Assert.IsTrue(world.Level.CanContinue);

            world.Level.ShowMenu();
            world.Level.WriteSnapshot(world.Progress);
            Assert.IsTrue(world.Progress.HasSnapshot, "в меню снимок не трогаем");

            Assert.IsFalse(world.Level.Restore(new LevelSnapshot { level = 2, cells = new int[3] }));
            world.Dispose();
        }

        /// <summary>Сервисы уровня без сцены на данных TestData.</summary>
        private sealed class World : IDisposable
        {
            private readonly TestData _data = new TestData();

            public readonly GameProgress Progress = new GameProgress();
            public readonly BoardModel Board = new BoardModel(5, 7, 10);
            public readonly MoveCounter Moves = new MoveCounter();
            public readonly PauseService Pause = new PauseService();
            public readonly OrderService Orders;
            public readonly LevelController Level;
            private readonly EconomyService _economy;
            private readonly FactoryService _factory;
            private readonly CollectionService _collection;
            private readonly FactoryConfig _factoryConfig;
            private readonly EconomyConfig _economyConfig;

            public World()
            {
                _economy = new EconomyService(Progress);
                _factoryConfig = ScriptableObject.CreateInstance<FactoryConfig>();
                _factoryConfig.stations = new StationData[0];
                _economyConfig = ScriptableObject.CreateInstance<EconomyConfig>();
                _factory = new FactoryService(_factoryConfig, _data.Crate, _economy, Progress);
                _collection = new CollectionService(Progress, _economy, _economyConfig, 10);
                Orders = new OrderService(new OrderGenerator(new RecipeBook(_data.Recipes), _data.Chain, _data.Rules), 3);
                Level = new LevelController(Board, new MergeRules(false), Moves, new CrateService(Board, _data.Crate, Moves),
                    new LevelFactory(_data.Curve), Orders, _data.Rules)
                {
                    Economy = _economy,
                    EconomyConfig = _economyConfig,
                    Progress = Progress,
                };
            }

            public void Watch(SaveService save) =>
                save.Watch(Progress, Board, Moves, Level, _economy, _factory, _collection, Pause);

            public void Dispose()
            {
                UnityEngine.Object.DestroyImmediate(_factoryConfig);
                UnityEngine.Object.DestroyImmediate(_economyConfig);
                _data.Dispose();
            }
        }
    }
}
