using FruitFactory.Core;
using FruitFactory.Core.Interfaces;
using FruitFactory.Core.Logging;
using FruitFactory.Core.Storage;
using FruitFactory.Core.Ticking;
using FruitFactory.Core.Tweening;
using FruitFactory.Gameplay;
using FruitFactory.Gameplay.Audio;
using FruitFactory.Gameplay.Board;
using FruitFactory.Gameplay.Collection;
using FruitFactory.Gameplay.Cosmetics;
using FruitFactory.Gameplay.Crate;
using FruitFactory.Gameplay.Data;
using FruitFactory.Gameplay.DebugTools;
using FruitFactory.Gameplay.Economy;
using FruitFactory.Gameplay.Factory;
using FruitFactory.Gameplay.Input;
using FruitFactory.Gameplay.Layout;
using FruitFactory.Gameplay.Level;
using FruitFactory.Gameplay.Monetization;
using FruitFactory.Gameplay.Moves;
using FruitFactory.Gameplay.Orders;
using FruitFactory.Gameplay.Quality;
using FruitFactory.Gameplay.Recipes;
using FruitFactory.Gameplay.Rewards;
using FruitFactory.Gameplay.Save;
using FruitFactory.Gameplay.View;
using FruitFactory.Platform.Simulation;
using FruitFactory.UI;
using FruitFactory.UI.Localization;
using FruitFactory.UI.Orders;
using UnityEngine;

namespace FruitFactory.App
{
    /// <summary>
    /// Composition root, порядок инициализации раздела 8: конфиг → платформа → сохранения (локальные + облако, слияние) → язык →
    /// сервисы → сцена → UI → GameReady и запуск TickRunner. Игра стартует на главном экране.
    /// </summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        [SerializeField] private GameConfig _config;
        [SerializeField] private TickRunner _tickRunner;
        [SerializeField] private LayoutRig _layoutRig;
        [SerializeField] private BoardView _boardView;
        [SerializeField] private DragController _dragController;
        [SerializeField] private CrateView _crateView;
        [SerializeField] private OrdersView _ordersView;
        [SerializeField] private UIRoot _uiRoot;
        [Tooltip("С какого уровня начинать, пока нет сохранений (Ф7).")]
        [Min(1)] [SerializeField] private int _startLevel = 1;
        [SerializeField] private BoardDebugOverlay _debugOverlay;

        private PauseService _pause;
        private PointerInput _input;
        private IPlatformService _platform;
        private LevelController _level;
        private LocalizationService _localization;
        private SaveService _save;
        private SaveService.Limits _limits;

        public GameContext Context { get; private set; }

        private void Awake()
        {
            if (!ValidateReferences())
                return;

            // 1. Конфиг.
            var config = _config;

            // 2. Платформа: адаптер Яндекса, если зарегистрирован, иначе симуляция.
            _platform = PlatformFactory.Override?.Invoke() ?? new EditorPlatformService();

            // 3. Сохранения: локальная копия + облако → слияние; дальше — на загруженном прогрессе.
            _save = new SaveService(new PlayerPrefsStorage(), _platform);
            _limits = new SaveService.Limits
            {
                Stations = config.Factory.stations.Length,
                MaxStationLevel = MaxStationLevel(config.Factory),
                Fruits = config.Chain.MaxLevel,
                Cells = config.Board.Columns * config.Board.Rows,
            };
            _save.Load(_limits, Init);
        }

        private void Init(GameProgress progress)
        {
            var config = _config;

            // 4. Язык платформы: в Яндексе известен после получения данных SDK — вместе с облаком.
            _localization = new LocalizationService(config.Localization, LocalizationService.FromCode(_platform.LanguageCode));
            if (progress.saveCounter == 0)
                progress.level = _startLevel;

            // 5. Сервисы.
            _pause = new PauseService();
            var tweens = new TweenRunner(config.TweenCapacity);
            _input = new PointerInput(new LegacyPointerSource());
            var board = new BoardModel(config.Board.Columns, config.Board.Rows, config.Chain.MaxLevel);
            var mergeRules = new MergeRules(config.Rules.juicyMerge);
            var economy = new EconomyService(progress);
            var factory = new FactoryService(config.Factory, config.Crate, economy, progress);
            var collection = new CollectionService(progress, economy, config.Economy, config.Chain.MaxLevel);
            var moves = new MoveCounter();
            var crate = new CrateService(board, config.Crate, moves);
            var orders = new OrderService(
                new OrderGenerator(new RecipeBook(config.Recipes), config.Chain, config.Rules), config.Rules.orderSlots);
            _level = new LevelController(board, mergeRules, moves, crate,
                new LevelFactory(config.LevelCurve, config.Tutorials, config.Worms), orders, config.Rules)
            {
                EffectsProvider = () => factory.Effects,
                Economy = economy,
                EconomyConfig = config.Economy,
                Progress = progress,
            };
            collection.Attach(board);

            // 6. Сцена.
            _layoutRig.Init(config.Board.Layout);
            Context = new GameContext(config, _pause, _tickRunner, tweens, _input, _layoutRig, board, mergeRules,
                moves, _level, progress, economy, factory, collection);
            _tickRunner.Register(_input, TickPhase.Input);
            _tickRunner.Register(tweens, TickPhase.Tween);
            _tickRunner.Register(_layoutRig, TickPhase.View);
            _tickRunner.Register(new QualityService(_platform.IsMobile), TickPhase.View);
            _pause.PausedChanged += OnPausedChanged;
            _platform.PauseRequested += OnPlatformPause;
            _level.StateChanged += OnLevelState;
            _boardView.Init(Context);
            _crateView.Init(Context, moves);
            _ordersView.Init(Context, _boardView);

            // 7. Интерфейс; поле не получает касания под экранами и кнопками.
            var ads = new AdService(_platform, _pause, new InterstitialPolicy(config.Ads), () => Time.realtimeSinceStartup,
                () => _save.Flush());
            var offers = new RewardedOffers(_level, moves, economy, config.Economy, config.Ads);
            var backgrounds = new BackgroundService(config.Backgrounds, progress, economy);
            new BackgroundView(transform, backgrounds, _layoutRig);
            var audio = new AudioManager(config.Audio, transform);
            audio.Watch(board, _level, orders, factory, collection);
            audio.ApplySettings(progress.musicOn, progress.soundOn);
            audio.Vibrate = ms =>
            {
                if (progress.vibrationOn && _platform.IsMobile)
                    _platform.Vibrate(ms);
            };
            var daily = new DailyBonusService(config.Economy, progress, economy, NowMs);
            _uiRoot.Init(Context, _localization, _platform, ads, offers, audio, backgrounds, daily);
            _dragController.Init(Context, _boardView, _level, _crateView, _uiRoot);
            if (_debugOverlay != null)
                _debugOverlay.Init(Context, _boardView);
            if (!(_level.CanContinue && _level.Restore(progress.snapshot)))
                _level.StartLevel(progress.level);
            _level.ShowMenu();
            _uiRoot.OfferDailyBonus();

            // Автосохранение подключается после стартовой раскладки, чтобы она не затёрла снимок начатого уровня.
            _save.Watch(progress, board, moves, _level, economy, factory, collection, _pause, backgrounds, daily);
            _tickRunner.Register(_save, TickPhase.Logic);
            _platform.AccountChanged += OnAccountChanged;
            _save.Reloaded += () =>
            {
                economy.Reload();
                factory.Reload();
                backgrounds.Reload();
                _level.ShowMenu();
            };

            // 8. Игра готова: LoadingAPI.ready, TickRunner начинает тикать.
            _platform.NotifyGameReady();
            _tickRunner.Init(_pause);
            GameLog.Info(nameof(GameBootstrap), "Инициализация завершена.");
        }

        private void OnDestroy()
        {
            if (_pause != null)
                _pause.PausedChanged -= OnPausedChanged;
            if (_platform != null)
            {
                _platform.PauseRequested -= OnPlatformPause;
                _platform.AccountChanged -= OnAccountChanged;
            }
            if (_level != null)
                _level.StateChanged -= OnLevelState;
        }

#if !UNITY_EDITOR
        // В редакторе фокус теряется при любом клике вне Game view — пауза мешала бы отладке.
        private void OnApplicationFocus(bool hasFocus) => _pause?.Set(PauseReason.TabHidden, !hasFocus);
#endif

        private void OnPlatformPause(bool paused) => _pause.Set(PauseReason.Platform, paused);

        /// <summary>Вход или выбор другого профиля: слить сохранения заново и вернуться в меню (раздел 12).</summary>
        private void OnAccountChanged() => _save.Reload(_limits);

        /// <summary>Время для ежедневного бонуса: серверное, если платформа его даёт, иначе часы устройства.</summary>
        private long NowMs()
        {
            var server = _platform.ServerTimeMs;
            return server > 0 ? server : System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        }

        private static int MaxStationLevel(FactoryConfig factory)
        {
            var max = 0;
            foreach (var station in factory.stations)
                if (station != null)
                    max = Mathf.Max(max, station.MaxLevel);
            return max;
        }

        /// <summary>GameplayStart — при входе в Playing, GameplayStop — при выходе и на паузе (требования 1.19).</summary>
        private void OnLevelState(LevelState state)
        {
            if (state == LevelState.Playing && !_pause.IsPaused)
                _platform.GameplayStart();
            else
                _platform.GameplayStop();
        }

        private void OnPausedChanged(bool paused)
        {
            AudioListener.pause = paused;
            if (paused)
            {
                _input.Cancel();
                _platform.GameplayStop();
            }
            else if (_level.State == LevelState.Playing)
            {
                _platform.GameplayStart();
            }
        }

        [ContextMenu("Debug/Toggle Menu Pause")]
        private void ToggleMenuPause() =>
            _pause?.Set(PauseReason.Menu, (_pause.Reasons & PauseReason.Menu) == 0);

        private bool ValidateReferences()
        {
            if (_config == null)
            {
                GameLog.Error(nameof(GameBootstrap), "Не назначен GameConfig.");
                return false;
            }

            var ok = true;
            var missing = _config.FindMissingReferences();
            if (missing.Length > 0)
            {
                GameLog.Error(nameof(GameBootstrap), $"В GameConfig не заполнено: {missing}.");
                ok = false;
            }

            ok &= Require(_tickRunner, nameof(TickRunner));
            ok &= Require(_layoutRig, nameof(LayoutRig));
            ok &= Require(_boardView, nameof(BoardView));
            ok &= Require(_dragController, nameof(DragController));
            ok &= Require(_crateView, nameof(CrateView));
            ok &= Require(_ordersView, nameof(OrdersView));
            ok &= Require(_uiRoot, nameof(UIRoot));
            return ok;
        }

        private static bool Require(Object reference, string name)
        {
            if (reference != null)
                return true;
            GameLog.Error(nameof(GameBootstrap), $"Не назначен {name}.");
            return false;
        }
    }
}
