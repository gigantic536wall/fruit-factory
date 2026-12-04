using System;
using FruitFactory.Gameplay.Data;
using FruitFactory.Gameplay.Economy;
using FruitFactory.Gameplay.Save;

namespace FruitFactory.Gameplay.Factory
{
    /// <summary>
    /// Уровни цехов и покупки: цена n-й покупки из FactoryConfig.prices, оплата через EconomyService.
    /// Эффекты считаются из текущих уровней: у каждого уровня цеха абсолютные значения (StationData.Tier).
    /// </summary>
    public sealed class FactoryService
    {
        private readonly FactoryConfig _config;
        private readonly CrateConfig _crate;
        private readonly EconomyService _economy;
        private readonly GameProgress _progress;

        public FactoryService(FactoryConfig config, CrateConfig crate, EconomyService economy, GameProgress progress)
        {
            _config = config;
            _crate = crate;
            _economy = economy;
            _progress = progress;
            if (_progress.stationLevels == null || _progress.stationLevels.Length != config.stations.Length)
            {
                // Новый цех в данных (5-й — Теплица): старые уровни сохраняются, новые — с нуля.
                var levels = new int[config.stations.Length];
                if (_progress.stationLevels != null)
                    Array.Copy(_progress.stationLevels, levels, Math.Min(levels.Length, _progress.stationLevels.Length));
                _progress.stationLevels = levels;
            }
            Effects = Compute(_config, _crate, _progress.stationLevels);
        }

        /// <summary>Цех (индекс) получил новый уровень.</summary>
        public event Action<int, int> Upgraded;

        public FactoryEffects Effects { get; private set; }

        public int StationCount => _config.stations.Length;

        public StationData Station(int index) => _config.stations[index];

        public int LevelOf(int station) => _progress.stationLevels[station];

        public int Purchases
        {
            get
            {
                var sum = 0;
                foreach (var level in _progress.stationLevels)
                    sum += level;
                return sum;
            }
        }

        /// <summary>Цена следующей покупки; -1 — всё куплено.</summary>
        public int NextPrice => Purchases < _config.prices.Length && !AllMaxed ? _config.prices[Purchases] : -1;

        private bool AllMaxed
        {
            get
            {
                for (var i = 0; i < StationCount; i++)
                    if (Station(i) != null && LevelOf(i) < Station(i).MaxLevel)
                        return false;
                return true;
            }
        }

        public bool CanUpgrade(int station) =>
            station >= 0 && station < StationCount && LevelOf(station) < Station(station).MaxLevel &&
            NextPrice >= 0 && _economy.CanAfford(NextPrice);

        public bool TryUpgrade(int station)
        {
            if (!CanUpgrade(station) || !_economy.TrySpend(NextPrice))
                return false;

            var level = ++_progress.stationLevels[station];
            Effects = Compute(_config, _crate, _progress.stationLevels);
            Upgraded?.Invoke(station, level);
            return true;
        }

        /// <summary>Прогресс заменён (загружено другое сохранение): пересчитать эффекты.</summary>
        public void Reload() => Effects = Compute(_config, _crate, _progress.stationLevels);

        /// <summary>Эффекты для произвольных уровней цехов — для симулятора баланса.</summary>
        public static FactoryEffects Compute(FactoryConfig config, CrateConfig crate, int[] stationLevels)
        {
            var p2 = crate.p2Base;
            var p3 = crate.p3Base;
            var moves = 0;
            var tier = 0;
            var bonus = 0f;
            var hp = 0;
            for (var s = 0; s < config.stations.Length && s < stationLevels.Length; s++)
            {
                var level = stationLevels[s];
                var station = config.stations[s];
                if (level <= 0 || station == null || level > station.tiers.Length)
                    continue;
                foreach (var effect in station.tiers[level - 1].effects)
                {
                    switch (effect.kind)
                    {
                        case StationEffectKind.CrateP2:
                            p2 = effect.value;
                            break;
                        case StationEffectKind.CrateP3:
                            p3 = effect.value;
                            break;
                        case StationEffectKind.StartMoves:
                            moves = (int)effect.value;
                            break;
                        case StationEffectKind.RecipeTier:
                            tier = (int)effect.value;
                            break;
                        case StationEffectKind.OrderBonus:
                            bonus = effect.value;
                            break;
                        case StationEffectKind.FruitHp:
                            hp = (int)effect.value;
                            break;
                    }
                }
            }

            return new FactoryEffects(p2, p3, moves, tier, bonus, hp);
        }
    }
}
