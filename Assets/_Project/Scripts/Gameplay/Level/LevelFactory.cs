using System;
using FruitFactory.Core.Random;
using FruitFactory.Gameplay.Data;

namespace FruitFactory.Gameplay.Level
{
    /// <summary>Номер уровня и попытки → LevelSetup. Seed попытки = SeedFrom(уровень, попытка).</summary>
    public sealed class LevelFactory
    {
        private readonly LevelCurve _curve;
        private readonly TutorialLevelData[] _tutorials;
        private readonly WormConfig _worms;

        /// <param name="tutorials">Обучающие уровни; null — все уровни из кривой (симулятор баланса).</param>
        /// <param name="worms">Червяки по полосам; null — без червяков (симулятор баланса, тесты).</param>
        public LevelFactory(LevelCurve curve, TutorialLevelData[] tutorials = null, WormConfig worms = null)
        {
            if (curve == null || curve.bands.Length == 0 || curve.rows.Length == 0)
                throw new ArgumentException("LevelCurve пустая.", nameof(curve));
            _curve = curve;
            _tutorials = tutorials;
            _worms = worms;
        }

        public LevelSetup Create(int level, int attempt)
        {
            if (level < 1)
                throw new ArgumentOutOfRangeException(nameof(level));

            var band = _curve.BandFor(level);
            var row = _curve.RowFor(level);
            var setup = new LevelSetup
            {
                Level = level,
                Attempt = Math.Max(1, attempt),
                Seed = SeededRandom.SeedFrom(level, Math.Max(1, attempt)),
                Moves = row.moves,
                Orders = row.orders,
                BaseLevel = band.baseLevel,
                OrderMinLevel = band.orderMinLevel,
                OrderMaxLevel = band.orderMaxLevel,
                Boxes = row.boxes,
                StartFruits = row.startFruits,
                Hard = row.hard,
            };

            var wormBand = _worms != null ? _worms.BandFor(level) : null;
            if (wormBand != null && wormBand.spawnChance > 0f)
            {
                setup.WormChance = Math.Min(1f, wormBand.spawnChance * (row.hard ? _worms.hardChanceMultiplier : 1f));
                setup.WormDouble = wormBand.doubleChance;
                setup.WormEatMoves = wormBand.eatMoves;
                setup.WormMax = wormBand.maxOnBoard;
            }

            var tutorial = TutorialLevels.Find(_tutorials, level);
            if (tutorial != null)
            {
                setup.Tutorial = tutorial;
                if (tutorial.moves > 0)
                    setup.Moves = tutorial.moves;
                if (tutorial.orders != null && tutorial.orders.Length > 0)
                    setup.Orders = tutorial.orders.Length;
                setup.Boxes = 0;
                setup.Hard = false;
                setup.WormChance = 0f;
            }

            return setup;
        }
    }
}
