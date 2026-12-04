using System;
using FruitFactory.Core;
using FruitFactory.Core.Interfaces;
using FruitFactory.Gameplay.Board;
using FruitFactory.Gameplay.Crate;
using FruitFactory.Gameplay.Data;
using FruitFactory.Gameplay.Economy;
using FruitFactory.Gameplay.Level;
using FruitFactory.Gameplay.Monetization;
using FruitFactory.Gameplay.Moves;
using FruitFactory.Gameplay.Orders;
using FruitFactory.Gameplay.Recipes;
using FruitFactory.Gameplay.Save;
using NUnit.Framework;
using UnityEngine;

namespace FruitFactory.Tests.EditMode
{
    /// <summary>Реклама (раздел 14): один запрос, пауза, награда после закрытия ровно раз, правила interstitial.</summary>
    public class AdTests
    {
        private enum Outcome
        {
            Rewarded,
            Closed,
            Failed,
        }

        /// <summary>Платформа, которая отвечает, когда скажет тест (реклама «идёт», пока не вызван Close).</summary>
        private sealed class ManualPlatform : IPlatformService
        {
            public Outcome Next = Outcome.Rewarded;
            public int RewardedRequests;
            public int InterstitialRequests;
            private Action _rewarded;
            private Action _closed;

            public event Action<bool> PauseRequested { add { } remove { } }

            public event Action AccountChanged { add { } remove { } }

            public string LanguageCode => "ru";
            public bool IsMobile => false;
            public bool IsAuthorized => false;
            public long ServerTimeMs => 0;

            public void NotifyGameReady() { }
            public void GameplayStart() { }
            public void GameplayStop() { }
            public void LoadCloud(Action<string> onLoaded) => onLoaded(null);
            public void SaveCloud(string data, bool flush) { }
            public void RequestAuth(Action<bool> onDone) => onDone(false);
            public void Vibrate(int milliseconds) { }

            public void ShowInterstitial(Action onClosed)
            {
                InterstitialRequests++;
                _closed = onClosed;
            }

            public void ShowRewarded(string rewardId, Action onRewarded, Action onClosed)
            {
                RewardedRequests++;
                _rewarded = onRewarded;
                _closed = onClosed;
            }

            /// <summary>Реклама кончилась с исходом Next; закрытие приходит дважды — как бывает у SDK.</summary>
            public void Close()
            {
                if (Next == Outcome.Rewarded)
                    _rewarded?.Invoke();
                _closed?.Invoke();
                _closed?.Invoke();
            }
        }

        private TestData _data;
        private AdsConfig _ads;
        private EconomyConfig _economyConfig;
        private ManualPlatform _platform;
        private PauseService _pause;
        private float _now;
        private int _saves;
        private AdService _service;
        private LevelController _level;
        private MoveCounter _moves;
        private BoardModel _board;
        private EconomyService _economy;
        private RewardedOffers _offers;

        [SetUp]
        public void SetUp()
        {
            _data = new TestData();
            _ads = ScriptableObject.CreateInstance<AdsConfig>();
            _economyConfig = ScriptableObject.CreateInstance<EconomyConfig>();
            _platform = new ManualPlatform();
            _pause = new PauseService();
            _now = 0f;
            _saves = 0;
            _service = new AdService(_platform, _pause, new InterstitialPolicy(_ads), () => _now, () => _saves++);

            var board = new BoardModel(5, 7, 10);
            _board = board;
            _moves = new MoveCounter();
            var progress = new GameProgress();
            _economy = new EconomyService(progress);
            var orders = new OrderService(new OrderGenerator(new RecipeBook(_data.Recipes), _data.Chain, _data.Rules), 3);
            _level = new LevelController(board, new MergeRules(false), _moves, new CrateService(board, _data.Crate, _moves),
                new LevelFactory(_data.Curve), orders, _data.Rules)
            {
                Economy = _economy,
                EconomyConfig = _economyConfig,
                Progress = progress,
            };
            _offers = new RewardedOffers(_level, _moves, _economy, _economyConfig, _ads);
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(_ads);
            UnityEngine.Object.DestroyImmediate(_economyConfig);
            _data.Dispose();
        }

        [Test]
        public void Rewarded_PausesUntilClosed_GrantsOnceAfterClose_IgnoresSecondTap()
        {
            _level.StartLevel(1);
            var before = _moves.Left;
            var results = 0;

            Assert.IsTrue(_service.TryShowRewarded(_offers.StartMoves, granted => results++));
            Assert.IsFalse(_service.TryShowRewarded(_offers.StartMoves, granted => results++), "второй запрос");
            Assert.IsTrue(_pause.IsPaused);
            Assert.AreEqual(before, _moves.Left, "до закрытия награды нет");

            _platform.Close();

            Assert.IsFalse(_pause.IsPaused);
            Assert.AreEqual(before + _ads.startMoves, _moves.Left);
            Assert.AreEqual(1, results, "onDone ровно один раз, хотя закрытие пришло дважды");
            Assert.AreEqual(1, _platform.RewardedRequests);
            Assert.AreEqual(1, _saves, "сохранение после награды");
            Assert.IsFalse(_offers.StartMoves.IsAvailable, "раз за попытку");
        }

        [Test]
        public void Rewarded_ClosedEarlyOrFailed_NoRewardNoPenalty_CanRetry()
        {
            _level.StartLevel(1);
            var before = _moves.Left;
            var granted = true;

            _platform.Next = Outcome.Closed;
            _service.TryShowRewarded(_offers.StartMoves, g => granted = g);
            _platform.Close();

            Assert.IsFalse(granted);
            Assert.AreEqual(before, _moves.Left);
            Assert.IsFalse(_pause.IsPaused);
            Assert.IsTrue(_offers.StartMoves.IsAvailable, "можно попробовать ещё раз");

            _platform.Next = Outcome.Failed;
            Assert.IsTrue(_service.TryShowRewarded(_offers.StartMoves, g => granted = g));
            _platform.Close();
            Assert.IsFalse(granted);
        }

        [Test]
        public void ExtraMoves_OnlyWhenOutOfMoves_TwicePerAttempt()
        {
            _level.StartLevel(1);
            Assert.IsFalse(_offers.ExtraMoves.IsAvailable, "не в OutOfMoves");
            _level.Begin();
            RunOutOfMoves();

            for (var i = 0; i < _ads.extraMovesPerAttempt; i++)
            {
                Assert.IsTrue(_offers.ExtraMoves.IsAvailable, "попытка " + i);
                _service.TryShowRewarded(_offers.ExtraMoves, null);
                _platform.Close();
                Assert.AreEqual(LevelState.Playing, _level.State);
                RunOutOfMoves();
            }

            Assert.IsFalse(_offers.ExtraMoves.IsAvailable);
            _level.Restart();
            _level.Begin();
            RunOutOfMoves();
            Assert.IsTrue(_offers.ExtraMoves.IsAvailable, "новая попытка — снова можно");
        }

        [Test]
        public void DoubleCoins_OnlyOnWinWithEnoughReward_Once()
        {
            Assert.IsFalse(_offers.DoubleCoins.IsAvailable);
            WinLevel();
            var reward = _level.LastReward;
            Assume.That(reward, Is.GreaterThanOrEqualTo(_ads.doubleCoinsMinReward));
            var coins = _economy.Coins;

            _service.TryShowRewarded(_offers.DoubleCoins, null);
            _platform.Close();

            Assert.AreEqual(coins + reward * (_economyConfig.doubleCoinsMultiplier - 1), _economy.Coins);
            Assert.IsFalse(_offers.DoubleCoins.IsAvailable);
        }

        [Test]
        public void Interstitial_RespectsLevelIntervalAndRewardedGap_AlwaysContinues()
        {
            var continued = 0;
            _now = 1000f;

            _service.ShowInterstitial(5, () => continued++);
            Assert.AreEqual(0, _platform.InterstitialRequests, "уровни 1–5 без рекламы");
            Assert.AreEqual(1, continued);

            _now = 100f;
            _service.ShowInterstitial(6, () => continued++);
            Assert.AreEqual(0, _platform.InterstitialRequests, "первые 150 с сессии");

            _now = 200f;
            _service.ShowInterstitial(6, () => continued++);
            Assert.AreEqual(1, _platform.InterstitialRequests);
            Assert.IsTrue(_pause.IsPaused);
            Assert.AreEqual(2, continued, "переход дальше — только после закрытия");
            _platform.Close();
            Assert.AreEqual(3, continued);
            Assert.IsFalse(_pause.IsPaused);

            _now = 300f;
            _service.ShowInterstitial(6, () => continued++);
            Assert.AreEqual(1, _platform.InterstitialRequests, "не чаще раза в 150 с");

            _level.StartLevel(7);
            _now = 340f;
            _service.TryShowRewarded(_offers.StartMoves, null);
            _platform.Close();
            _now = 360f;
            _service.ShowInterstitial(7, () => continued++);
            Assert.AreEqual(1, _platform.InterstitialRequests, "меньше 60 с после rewarded");
            _now = 401f;
            _service.ShowInterstitial(7, () => continued++);
            Assert.AreEqual(2, _platform.InterstitialRequests);
        }

        private void RunOutOfMoves()
        {
            // Пустое поле и ноль ходов: слить и сдать нечего, тап по ящику проверяет конец уровня.
            _board.Restore(new BoardSnapshot { columns = _board.Columns, rows = _board.Rows, cells = new int[_board.Count] });
            _moves.TrySpend(_moves.Left);
            _level.TapCrate();

            Assert.AreEqual(LevelState.OutOfMoves, _level.State);
        }

        private void WinLevel()
        {
            _level.StartLevel(1);
            _level.Begin();
            for (var guard = 0; guard < 500 && _level.State != LevelState.Won; guard++)
            {
                if (_level.State == LevelState.OutOfMoves)
                    _level.AddMoves(10);
                if (DeliverAny() || MergeAny())
                    continue;
                _level.TapCrate();
            }

            Assert.AreEqual(LevelState.Won, _level.State);
        }

        private bool MergeAny()
        {
            var board = _board;
            for (var i = 0; i < board.Count; i++)
                for (var j = i + 1; j < board.Count; j++)
                    if (board[i].IsFruit && board[j].IsFruit && board[i].Level == board[j].Level && _level.TryDrop(i, j))
                        return true;
            return false;
        }

        private bool DeliverAny()
        {
            var board = _board;
            for (var i = 0; i < board.Count; i++)
            {
                if (!board[i].IsFruit)
                    continue;
                var slot = _level.Orders.FindSlotNeeding(board[i].Level);
                if (slot >= 0 && _level.TryDeliver(i, slot))
                    return true;
            }

            return false;
        }
    }
}
