using FruitFactory.Gameplay.Collection;
using FruitFactory.Gameplay.Data;
using FruitFactory.Gameplay.Economy;
using FruitFactory.Gameplay.Rewards;
using FruitFactory.Gameplay.Save;
using NUnit.Framework;
using UnityEngine;

namespace FruitFactory.Tests.EditMode
{
    /// <summary>Ежедневный бонус (серия, пропуск, ×2) и счётчики коллекции «12/50» с наградой за полную карточку.</summary>
    public class RewardsTests
    {
        private const long Day = 24L * 60 * 60 * 1000;

        private EconomyConfig _config;
        private GameProgress _progress;
        private EconomyService _economy;
        private long _now;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<EconomyConfig>();
            _config.dailyRewards = new[] { 10, 20, 30 };
            _config.collectionGoal = 3;
            _config.collectionGoalRewardPerLevel = 5;
            _config.collectionBonusPerLevel = 1;
            _progress = new GameProgress();
            _economy = new EconomyService(_progress);
            _now = 1000 * Day + 5;
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        private DailyBonusService Daily() => new DailyBonusService(_config, _progress, _economy, () => _now);

        [Test]
        public void Daily_StreakGrows_OncePerDay_WrapsAfterLast()
        {
            var daily = Daily();

            Assert.IsTrue(daily.CanClaim);
            Assert.AreEqual(10, daily.Claim());
            Assert.IsFalse(daily.CanClaim, "второй раз в тот же день нельзя");
            Assert.AreEqual(0, daily.Claim());

            _now += Day;
            Assert.AreEqual(20, daily.Claim());
            _now += Day;
            Assert.AreEqual(30, daily.Claim());
            _now += Day;
            Assert.AreEqual(10, daily.Claim(), "после последнего дня — снова первый");
            Assert.AreEqual(70, _economy.Coins);
        }

        [Test]
        public void Daily_MissedDay_ResetsStreak_DoubleOfferPaysTwice()
        {
            var daily = Daily();
            daily.Claim();
            _now += Day;
            daily.Claim();

            _now += 3 * Day;
            Assert.AreEqual(0, daily.DayIndex, "пропуск — серия сначала");
            var offer = new DailyDoubleOffer(daily);
            Assert.IsTrue(offer.IsAvailable);
            offer.Grant();
            Assert.AreEqual(10 + 20 + 20, _economy.Coins, "×2 к первому дню");
            Assert.IsFalse(offer.IsAvailable);
        }

        [Test]
        public void Collection_CountsEveryFruit_RewardsFullCardOnce()
        {
            var collection = new CollectionService(_progress, _economy, _config, 10);
            var goals = 0;
            collection.GoalReached += (level, reward) => goals++;

            collection.Register(4);
            collection.Register(4);
            Assert.AreEqual(2, collection.Collected(4));
            Assert.AreEqual(4, _economy.Coins, "только бонус открытия: 1 × 4");

            collection.Register(4);
            collection.Register(4);
            Assert.AreEqual(3, collection.Collected(4), "счётчик не больше цели");
            Assert.AreEqual(1, goals);
            Assert.AreEqual(4 + 5 * 4, _economy.Coins, "награда за полную карточку — один раз");
        }
    }
}
