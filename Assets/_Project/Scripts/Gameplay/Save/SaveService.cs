using System;
using FruitFactory.Core;
using FruitFactory.Core.Interfaces;
using FruitFactory.Core.Logging;
using FruitFactory.Gameplay.Board;
using FruitFactory.Gameplay.Collection;
using FruitFactory.Gameplay.Cosmetics;
using FruitFactory.Gameplay.Economy;
using FruitFactory.Gameplay.Factory;
using FruitFactory.Gameplay.Level;
using FruitFactory.Gameplay.Moves;
using FruitFactory.Gameplay.Rewards;

namespace FruitFactory.Gameplay.Save
{
    /// <summary>
    /// Единственный, кто пишет сохранения (раздел 12). Загрузка: локальная основная копия (или резервная) + облако →
    /// слияние → миграции → санитайзер. Автосохранение по таблице: действие на поле — локально не чаще раза в секунду;
    /// победа, проигрыш, покупка, новый фрукт — локально сразу, в облако не чаще раза в 15 с; облако по таймеру каждые
    /// 30 с, если есть несохранённое; пауза (скрытая вкладка, реклама) — всё сразу (flush).
    /// </summary>
    public sealed class SaveService : ITickable
    {
        public const string MainKey = "ff_save";
        public const string BackupKey = "ff_save_backup";
        public const float LocalInterval = 1f;
        public const float CloudMinInterval = 15f;
        public const float CloudTimer = 30f;

        private readonly ISaveStorage _local;
        private readonly IPlatformService _platform;

        private GameProgress _progress;
        private LevelController _level;
        private bool _cloudWritable = true;
        private bool _localDirty;
        private bool _cloudDirty;
        private bool _cloudUrgent;
        private float _time;
        private float _lastLocal = float.NegativeInfinity;
        private float _lastCloud = float.NegativeInfinity;

        public SaveService(ISaveStorage local, IPlatformService platform)
        {
            _local = local;
            _platform = platform;
        }

        /// <summary>Пределы данных для санитайзера.</summary>
        public struct Limits
        {
            public int Stations;
            public int MaxStationLevel;
            public int Fruits;
            public int Cells;
        }

        /// <summary>Сохранение заменено другой копией (смена аккаунта): экраны перечитывают прогресс.</summary>
        public event Action Reloaded;

        public int LocalWrites { get; private set; }

        public int CloudWrites { get; private set; }

        /// <summary>Облако принимает записи (версия сохранения не новее игры).</summary>
        public bool CloudWritable => _cloudWritable;

        /// <summary>Загрузить и слить копии; onLoaded получает готовый прогресс (новая игра, если копий нет).</summary>
        public void Load(Limits limits, Action<GameProgress> onLoaded)
        {
            var local = SaveEnvelope.Unpack(_local.Read(MainKey));
            if (local == null)
            {
                local = SaveEnvelope.Unpack(_local.Read(BackupKey));
                if (local != null)
                    GameLog.Warning(nameof(SaveService), "Основная копия повреждена, загружена резервная.");
            }

            _platform.LoadCloud(data =>
            {
                var merged = SaveMerger.Merge(local, SaveEnvelope.Unpack(data)) ?? new GameProgress();
                Prepare(merged, limits);
                onLoaded?.Invoke(merged);
            });
        }

        /// <summary>Подписаться на события сервисов-владельцев; снимок уровня берётся у LevelController перед записью.</summary>
        public void Watch(GameProgress progress, BoardModel board, MoveCounter moves, LevelController level,
            EconomyService economy, FactoryService factory, CollectionService collection, PauseService pause,
            BackgroundService backgrounds = null, DailyBonusService daily = null)
        {
            _progress = progress;
            _level = level;
            board.Changed += _ => MarkDirty();
            moves.Changed += _ => MarkDirty();
            economy.CoinsChanged += _ => MarkDirty();
            factory.Upgraded += (_, __) => SaveImportant();
            collection.Discovered += (_, __) => SaveImportant();
            level.Pests.Changed += _ => MarkDirty();
            if (backgrounds != null)
                backgrounds.Changed += SaveImportant;
            if (daily != null)
                daily.Claimed += _ => SaveImportant();
            collection.GoalReached += (_, __) => SaveImportant();
            level.StateChanged += OnLevelState;
            pause.PausedChanged += paused =>
            {
                if (paused)
                    Flush();
            };
        }

        /// <summary>Действие игрока: локально не чаще раза в секунду, облако — по таймеру.</summary>
        public void MarkDirty()
        {
            _localDirty = true;
            _cloudDirty = true;
        }

        /// <summary>Важное событие: локально сразу, в облако сразу, но не чаще раза в 15 с.</summary>
        public void SaveImportant()
        {
            WriteLocal();
            _cloudDirty = true;
            _cloudUrgent = true;
            TryWriteCloud();
        }

        /// <summary>Пауза или реклама: всё сразу, облако с flush.</summary>
        public void Flush()
        {
            if (_progress == null)
                return;
            WriteLocal();
            _cloudDirty = true;
            WriteCloud(true);
        }

        /// <summary>Сменился аккаунт: загрузить облако заново и слить с текущим прогрессом.</summary>
        public void Reload(Limits limits)
        {
            if (_progress == null)
                return;
            _level?.WriteSnapshot(_progress);
            var current = _progress.Clone();
            _platform.LoadCloud(data =>
            {
                var merged = SaveMerger.Merge(current, SaveEnvelope.Unpack(data)) ?? current;
                Prepare(merged, limits);
                _progress.CopyFrom(merged);
                Reloaded?.Invoke();
                Flush();
            });
        }

        public void Tick(float deltaTime)
        {
            _time += deltaTime;
            if (_localDirty && _time - _lastLocal >= LocalInterval)
                WriteLocal();
            if (_cloudDirty && (_cloudUrgent || _time - _lastCloud >= CloudTimer))
                TryWriteCloud();
        }

        private void Prepare(GameProgress progress, Limits limits)
        {
            _cloudWritable = SaveMerger.Migrate(progress, SaveMerger.Migrations);
            if (!_cloudWritable)
                GameLog.Warning(nameof(SaveService), "Сохранение новее игры: в облако в эту сессию не пишем.");
            SaveMerger.Sanitize(progress, limits.Stations, limits.MaxStationLevel, limits.Fruits, limits.Cells);
        }

        private void OnLevelState(LevelState state)
        {
            if (state == LevelState.Won || state == LevelState.OutOfMoves)
                SaveImportant();
            else
                MarkDirty();
        }

        private void WriteLocal()
        {
            if (_progress == null)
                return;
            _level?.WriteSnapshot(_progress);
            _progress.saveCounter++;
            var now = _platform.ServerTimeMs;
            if (now > 0)
                _progress.savedAtUnixMs = now;

            // Резервная копия — прошлая целая запись: обрезанная основная не потеряет прогресс.
            var previous = _local.Read(MainKey);
            if (SaveEnvelope.Unpack(previous) != null)
                _local.Write(BackupKey, previous);
            _local.Write(MainKey, SaveEnvelope.Pack(_progress));
            _localDirty = false;
            _lastLocal = _time;
            LocalWrites++;
        }

        private void TryWriteCloud()
        {
            if (_time - _lastCloud >= CloudMinInterval)
                WriteCloud(false);
        }

        private void WriteCloud(bool flush)
        {
            if (!_cloudWritable || !_cloudDirty || _progress == null)
                return;
            _platform.SaveCloud(_local.Read(MainKey) ?? SaveEnvelope.Pack(_progress), flush);
            _cloudDirty = false;
            _cloudUrgent = false;
            _lastCloud = _time;
            CloudWrites++;
        }
    }
}
