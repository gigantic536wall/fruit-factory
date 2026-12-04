using System;
using System.Collections.Generic;
using FruitFactory.Core.Logging;

namespace FruitFactory.Gameplay.Save
{
    /// <summary>Миграция сохранения с версии FromVersion на следующую.</summary>
    public interface ISaveMigration
    {
        int FromVersion { get; }

        void Apply(GameProgress progress);
    }

    /// <summary>
    /// Слияние локальной и облачной копий (раздел 12): база — копия с большим totalCoinsEarned (при равенстве — больший
    /// saveCounter); в неё — max уровня и цехов, объединение коллекции и фонов; снимок остаётся, только если он того же уровня.
    /// Затем миграции и санитайзер.
    /// </summary>
    public static class SaveMerger
    {
        /// <summary>Миграции по порядку версий; первая ожидается в v1.1 (ежедневные цели).</summary>
        public static readonly IReadOnlyList<ISaveMigration> Migrations = Array.Empty<ISaveMigration>();

        /// <summary>null, если копий нет — новая игра.</summary>
        public static GameProgress Merge(GameProgress local, GameProgress cloud)
        {
            if (local == null && cloud == null)
                return null;
            if (local == null || cloud == null)
                return (local ?? cloud).Clone();

            var localIsBase = local.totalCoinsEarned != cloud.totalCoinsEarned
                ? local.totalCoinsEarned > cloud.totalCoinsEarned
                : local.saveCounter >= cloud.saveCounter;
            var result = (localIsBase ? local : cloud).Clone();
            var other = localIsBase ? cloud : local;

            result.level = Math.Max(result.level, other.level);
            result.saveCounter = Math.Max(result.saveCounter, other.saveCounter);
            MaxInto(ref result.stationLevels, other.stationLevels);
            OrInto(ref result.discovered, other.discovered);
            OrInto(ref result.backgroundsOwned, other.backgroundsOwned);
            MaxInto(ref result.backgroundAdViews, other.backgroundAdViews);
            result.wormTipDone |= other.wormTipDone;
            MaxInto(ref result.collected, other.collected);
            OrInto(ref result.collectedRewarded, other.collectedRewarded);
            if (other.dailyDay > result.dailyDay)
            {
                result.dailyDay = other.dailyDay;
                result.dailyStreak = other.dailyStreak;
            }
            if (!result.HasSnapshot && other.HasSnapshot && other.snapshot.level == result.level)
                result.snapshot = other.snapshot;
            if (result.HasSnapshot && result.snapshot.level != result.level)
                result.snapshot = new LevelSnapshot();
            return result;
        }

        /// <summary>Миграции до CurrentVersion. false — версия сохранения новее игры (старый кэш): в облако не писать.</summary>
        public static bool Migrate(GameProgress progress, IReadOnlyList<ISaveMigration> migrations)
        {
            if (progress.version > GameProgress.CurrentVersion)
                return false;
            foreach (var migration in migrations)
            {
                if (migration.FromVersion != progress.version)
                    continue;
                migration.Apply(progress);
                progress.version = migration.FromVersion + 1;
            }

            progress.version = GameProgress.CurrentVersion;
            return true;
        }

        /// <summary>Привести значения в допустимые границы; плохой снимок выбрасывается.</summary>
        public static void Sanitize(GameProgress progress, int stations, int maxStationLevel, int fruits, int cellCount)
        {
            progress.level = Math.Max(1, progress.level);
            progress.coins = Math.Max(0, progress.coins);
            progress.totalCoinsEarned = Math.Max(progress.totalCoinsEarned, progress.coins);
            progress.stationLevels = Resize(progress.stationLevels, stations);
            for (var i = 0; i < progress.stationLevels.Length; i++)
                progress.stationLevels[i] = Math.Clamp(progress.stationLevels[i], 0, maxStationLevel);
            progress.discovered = Resize(progress.discovered, fruits);

            if (progress.snapshot == null)
                progress.snapshot = new LevelSnapshot();
            if (!progress.HasSnapshot)
                return;
            var snapshot = progress.snapshot;
            var valid = snapshot.level == progress.level && snapshot.cells != null && snapshot.cells.Length == cellCount
                        && snapshot.movesLeft >= 0;
            if (!valid)
            {
                GameLog.Warning(nameof(SaveMerger), $"Снимок уровня {snapshot.level} выброшен: не подходит прогрессу или полю.");
                progress.snapshot = new LevelSnapshot();
            }
        }

        private static void MaxInto(ref int[] target, int[] other)
        {
            if (other == null)
                return;
            target = Resize(target, Math.Max(target?.Length ?? 0, other.Length));
            for (var i = 0; i < other.Length; i++)
                target[i] = Math.Max(target[i], other[i]);
        }

        private static void OrInto(ref bool[] target, bool[] other)
        {
            if (other == null)
                return;
            target = Resize(target, Math.Max(target?.Length ?? 0, other.Length));
            for (var i = 0; i < other.Length; i++)
                target[i] |= other[i];
        }

        private static T[] Resize<T>(T[] array, int length)
        {
            if (array != null && array.Length == length)
                return array;
            var result = new T[length];
            if (array != null)
                Array.Copy(array, result, Math.Min(array.Length, length));
            return result;
        }
    }
}
