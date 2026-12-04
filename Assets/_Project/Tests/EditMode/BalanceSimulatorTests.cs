using FruitFactory.Gameplay.Data;
using FruitFactory.Gameplay.Simulation;
using NUnit.Framework;
using UnityEditor;

namespace FruitFactory.Tests.EditMode
{
    /// <summary>
    /// Приёмка 4.6: на независимом seed доля побед «среднего» игрока с ходами из LevelCurve совпадает
    /// с целью раздела 6 по полосам ±3 п. п. Падает, если кривую правили руками без Recalibrate.
    /// </summary>
    public class BalanceSimulatorTests
    {
        private const string ConfigPath = "Assets/_Project/Data/Config/GameConfig.asset";
        private const int Runs = 1000;
        private const ulong IndependentSeed = 9001;
        private const float Tolerance = 0.03f;

        [TestCase(1, 5)]
        [TestCase(6, 15)]
        [TestCase(16, 35)]
        [TestCase(36, 60)]
        public void WinRateByBand_MatchesTarget(int from, int to)
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            var simulator = new BalanceSimulator(config, config.Rules.debugJuiceTier);
            // Состояние фабрики — допущение калибровки, а не случайная величина: берём те же медианы.
            var medians = simulator.MedianPurchases(to, BalanceSimulator.CalibrationPlaythroughs, BalanceSimulator.CalibrationSeed);

            double actual = 0;
            double target = 0;
            for (var level = from; level <= to; level++)
            {
                var taps = simulator.Distribution(level, Runs, PlayerProfile.Average, IndependentSeed, medians[level - 1]);
                var moves = config.LevelCurve.RowFor(level).moves + simulator.CurrentEffects.ExtraMoves;
                actual += BalanceSimulator.WinRate(taps, moves);
                target += BalanceSimulator.TargetWinRate(level);
            }

            var count = to - from + 1;
            Assert.AreEqual(target / count, actual / count, Tolerance, $"уровни {from}–{to}");
        }

        [Test]
        public void TwelfthPurchase_HappensOnLevels55To62()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            var simulator = new BalanceSimulator(config, 1);
            var twelfth = new int[15];
            var purchaseLevel = new int[12];
            var atStart = new int[70];
            for (var run = 0; run < twelfth.Length; run++)
            {
                simulator.Playthrough(70, PlayerProfile.Average, IndependentSeed + (ulong)run, BalanceSimulator.DoubleCoinsShare,
                    BalanceSimulator.ExtraMovesShare, BalanceSimulator.RewardedExtraMoves, purchaseLevel, atStart);
                twelfth[run] = purchaseLevel[11] == 0 ? 999 : purchaseLevel[11];
            }

            System.Array.Sort(twelfth);
            Assert.That(twelfth[twelfth.Length / 2], Is.InRange(55, 62), "медиана уровня 12-й покупки");
        }

        [Test]
        public void Expert_WinsMoreOften_ThanNovice()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            var simulator = new BalanceSimulator(config, 1);
            const int level = 20;
            var moves = config.LevelCurve.RowFor(level).moves;

            var novice = BalanceSimulator.WinRate(simulator.Distribution(level, 500, PlayerProfile.Novice, 5), moves);
            var expert = BalanceSimulator.WinRate(simulator.Distribution(level, 500, PlayerProfile.Expert, 5), moves);

            Assert.Greater(expert, novice);
        }

        [Test]
        public void SameSeed_SameDistribution()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);

            var a = new BalanceSimulator(config, 1).Distribution(12, 50, PlayerProfile.Average, 3);
            var b = new BalanceSimulator(config, 1).Distribution(12, 50, PlayerProfile.Average, 3);

            CollectionAssert.AreEqual(a, b);
        }
    }
}
