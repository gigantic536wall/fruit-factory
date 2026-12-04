using System.Collections.Generic;
using FruitFactory.Core.Interfaces;
using FruitFactory.Core.Logging;
using FruitFactory.Core.Ticking;
using FruitFactory.Gameplay;
using FruitFactory.Gameplay.Audio;
using FruitFactory.Gameplay.Cosmetics;
using FruitFactory.Gameplay.Input;
using FruitFactory.Gameplay.Level;
using FruitFactory.Gameplay.Monetization;
using FruitFactory.Gameplay.Rewards;
using FruitFactory.UI.Hud;
using FruitFactory.UI.Localization;
using FruitFactory.UI.Popups;
using FruitFactory.UI.Screens;
using FruitFactory.UI.Tutorial;
using FruitFactory.UI.Widgets;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FruitFactory.UI
{
    /// <summary>
    /// Корень интерфейса: канвасы экраны (20) / HUD поверх них (25) / попапы (30), стек экранов, безопасная зона, ориентация (CanvasScaler
    /// по ширине в портрете и по высоте в альбоме), блокировка поля под открытым экраном или кнопкой.
    /// Переключает экраны по состоянию уровня; вью не решают правила — вызывают сервисы.
    /// </summary>
    public sealed class UIRoot : MonoBehaviour, IInputBlocker, ITickable
    {
        [SerializeField] private UiTheme _theme = new UiTheme();

        private readonly List<UiScreen> _stack = new List<UiScreen>();
        private readonly List<RaycastResult> _hits = new List<RaycastResult>();
        private CanvasScaler[] _scalers;
        private RectTransform[] _safeAreas;
        private Rect _lastSafeArea;
        private Vector2 _lastScreen;
        private PointerEventData _pointer;
        private GameObject _adBlocker;

        public UiTheme Theme => _theme;
        public GameContext Context { get; private set; }
        public LocalizationService Localization { get; private set; }
        public IPlatformService Platform { get; private set; }
        public AdService Ads { get; private set; }
        public RewardedOffers Offers { get; private set; }
        public BackgroundService Backgrounds { get; private set; }
        public BackgroundAdOffer BackgroundOffer { get; private set; }
        public HudView Hud { get; private set; }
        public ToastView Toast { get; private set; }
        public TutorialOverlay Tutorial { get; private set; }
        public NewFruitCard NewFruit { get; private set; }

        public MenuScreen Menu { get; private set; }
        public LevelIntroScreen Intro { get; private set; }
        public WonScreen Won { get; private set; }
        public OutOfMovesScreen OutOfMoves { get; private set; }
        public SettingsScreen Settings { get; private set; }
        public FactoryScreen Factory { get; private set; }
        public CollectionScreen Collection { get; private set; }
        public BackgroundsScreen BackgroundsMenu { get; private set; }
        public DailyBonusScreen DailyBonus { get; private set; }
        public AboutScreen About { get; private set; }

        public AudioManager Audio { get; private set; }
        public DailyBonusService Daily { get; private set; }
        public DailyDoubleOffer DailyOffer { get; private set; }

        /// <summary>Экран шире, чем выше: экраны раскладываются в ширину.</summary>
        public bool IsLandscape { get; private set; }

        /// <summary>Сменилась ориентация (true — альбом).</summary>
        public event System.Action<bool> OrientationChanged;

        public void Init(GameContext ctx, LocalizationService localization, IPlatformService platform, AdService ads,
            RewardedOffers offers, AudioManager audio, BackgroundService backgrounds, DailyBonusService daily)
        {
            if (_theme.Font == null || _theme.Rounded == null)
            {
                GameLog.Error(nameof(UIRoot), "Init: в теме не назначены шрифт или скруглённый спрайт.");
                return;
            }

            // Тег <font="…"> в надписях ищет шрифт по имени — регистрируем оба шрифта темы.
            RegisterFont(_theme.Font);
            RegisterFont(_theme.FontBold);

            Context = ctx;
            Localization = localization;
            Platform = platform;
            Ads = ads;
            Offers = offers;
            Backgrounds = backgrounds;
            BackgroundOffer = new BackgroundAdOffer(backgrounds);
            Audio = audio;
            Daily = daily;
            DailyOffer = new DailyDoubleOffer(daily);
            IsLandscape = Screen.width >= Screen.height;
            EnsureEventSystem();

            var hudCanvas = Ui.Canvas(transform, "Canvas_Hud", 25);
            var screensCanvas = Ui.Canvas(transform, "Canvas_Screens", 20);
            var popupsCanvas = Ui.Canvas(transform, "Canvas_Popups", 30);
            _scalers = new[]
            {
                hudCanvas.GetComponent<CanvasScaler>(), screensCanvas.GetComponent<CanvasScaler>(),
                popupsCanvas.GetComponent<CanvasScaler>(),
            };
            var hudArea = Ui.Stretch(Ui.Rect(hudCanvas.transform, "SafeArea"));
            var screensArea = Ui.Stretch(Ui.Rect(screensCanvas.transform, "SafeArea"));
            var popupsArea = Ui.Stretch(Ui.Rect(popupsCanvas.transform, "SafeArea"));
            _safeAreas = new[] { hudArea, screensArea, popupsArea };
            _pointer = new PointerEventData(EventSystem.current);

            Hud = new HudView(this, hudArea);
            Toast = new ToastView(this, popupsArea);
            NewFruit = new NewFruitCard(this, hudArea);
            Tutorial = new TutorialOverlay(this, transform);

            Menu = Add(new MenuScreen(), screensArea, "MenuScreen");
            Intro = Add(new LevelIntroScreen(), screensArea, "LevelIntroScreen");
            Won = Add(new WonScreen(), screensArea, "WonScreen");
            OutOfMoves = Add(new OutOfMovesScreen(), screensArea, "OutOfMovesScreen");
            Factory = Add(new FactoryScreen(), screensArea, "FactoryScreen");
            Collection = Add(new CollectionScreen(), screensArea, "CollectionScreen");
            BackgroundsMenu = Add(new BackgroundsScreen(), screensArea, "BackgroundsScreen");
            DailyBonus = Add(new DailyBonusScreen(), popupsArea, "DailyBonusScreen");
            About = Add(new AboutScreen(), popupsArea, "AboutScreen");
            Settings = Add(new SettingsScreen(), popupsArea, "SettingsScreen");

            // На время рекламы интерфейс закрыт прозрачным блокером поверх всего (Canvas_Blocker из плана).
            _adBlocker = Ui.Stretch(Ui.Image(popupsCanvas.transform, "AdBlocker", null, new Color(0f, 0f, 0f, 0.01f), true)
                .rectTransform).gameObject;
            _adBlocker.SetActive(false);
            ads.ShowingChanged += OnAdShowing;
            ctx.Collection.GoalReached += (level, reward) =>
            {
                var fruit = ctx.Config.Chain.Get(level);
                Toast.Show(localization.Format(LocKeys.ToastCollectionGoal,
                    fruit != null ? localization.Get(LocKeys.Fruit(fruit.id)) : level.ToString(), reward));
            };

            // Щелчок на каждой кнопке интерфейса: кнопки собираются кодом, поэтому подписываем их здесь разом.
            foreach (var button in GetComponentsInChildren<Button>(true))
                button.onClick.AddListener(audio.PlayClick);

            ctx.Level.StateChanged += OnLevelState;
            ctx.Ticks.Register(this, TickPhase.View);
            ApplyLayout(true);
            OnLevelState(ctx.Level.State);
        }

        private void OnDestroy()
        {
            if (Ads != null)
                Ads.ShowingChanged -= OnAdShowing;
            if (Context != null)
                Context.Level.StateChanged -= OnLevelState;
            Hud?.Dispose();
            Tutorial?.Dispose();
            NewFruit?.Dispose();
        }

        /// <summary>Есть открытый экран — поле не трогаем.</summary>
        public bool AnyScreenOpen => _stack.Count > 0;

        /// <summary>Шрифт по умолчанию TMP регистрирует сам, повторная регистрация бросает исключение.</summary>
        private static void RegisterFont(TMP_FontAsset font)
        {
            if (font != null && !MaterialReferenceManager.TryGetFontAsset(font.hashCode, out _))
                MaterialReferenceManager.AddFontAsset(font);
        }

        public void Open(UiScreen screen)
        {
            if (_stack.Contains(screen))
                _stack.Remove(screen);
            _stack.Add(screen);
            screen.SetVisible(true);
        }

        public void Close(UiScreen screen)
        {
            _stack.Remove(screen);
            screen.SetVisible(false);
        }

        public void CloseAll()
        {
            foreach (var screen in _stack)
                screen.SetVisible(false);
            _stack.Clear();
        }

        /// <summary>Закрыть все и открыть один.</summary>
        public void Show(UiScreen screen)
        {
            CloseAll();
            Open(screen);
        }

        public bool IsBlocked(Vector2 screen)
        {
            if (AnyScreenOpen || (Ads != null && Ads.IsShowing))
                return true;
            if (EventSystem.current == null)
                return false;
            _pointer.position = screen;
            _hits.Clear();
            EventSystem.current.RaycastAll(_pointer, _hits);
            return _hits.Count > 0;
        }

        public void Tick(float deltaTime)
        {
            ApplyLayout(false);
            Toast.Tick(deltaTime);
            NewFruit.Tick(deltaTime);
        }

        private void OnLevelState(LevelState state)
        {
            switch (state)
            {
                case LevelState.Menu:
                    Show(Menu);
                    break;
                case LevelState.Intro:
                    Show(Intro);
                    break;
                case LevelState.Playing:
                    CloseAll();
                    break;
                case LevelState.Won:
                    Show(Won);
                    break;
                case LevelState.OutOfMoves:
                    Show(OutOfMoves);
                    break;
            }

            Hud.Refresh();
        }

        private void OnAdShowing(bool showing)
        {
            _adBlocker.transform.SetAsLastSibling();
            _adBlocker.SetActive(showing);
        }

        /// <summary>При входе в игру: бонус дня, если его ещё не забирали сегодня.</summary>
        public void OfferDailyBonus()
        {
            if (Daily != null && Daily.CanClaim)
                Open(DailyBonus);
        }

        /// <summary>Реклама не показалась или закрыта раньше — тост, без штрафа.</summary>
        public void OnRewardedDone(bool granted)
        {
            if (!granted)
                Toast.Show(Localization.Get(LocKeys.ToastAdUnavailable));
        }

        private T Add<T>(T screen, RectTransform parent, string name) where T : UiScreen
        {
            screen.Create(this, parent, name);
            return screen;
        }

        /// <summary>Портрет — CanvasScaler по ширине, альбом — по высоте; безопасная зона — для всех канвасов.</summary>
        private void ApplyLayout(bool force)
        {
            var screen = new Vector2(Screen.width, Screen.height);
            var safe = Screen.safeArea;
            if (!force && screen == _lastScreen && safe == _lastSafeArea)
                return;
            _lastScreen = screen;
            _lastSafeArea = safe;

            var match = screen.x < screen.y ? 0f : 1f;
            foreach (var scaler in _scalers)
                scaler.matchWidthOrHeight = match;
            var landscape = screen.x >= screen.y;
            if (landscape != IsLandscape)
            {
                IsLandscape = landscape;
                OrientationChanged?.Invoke(landscape);
            }

            if (screen.x <= 0f || screen.y <= 0f)
                return;
            var min = new Vector2(safe.xMin / screen.x, safe.yMin / screen.y);
            var max = new Vector2(safe.xMax / screen.x, safe.yMax / screen.y);
            foreach (var area in _safeAreas)
            {
                area.anchorMin = min;
                area.anchorMax = max;
                area.offsetMin = Vector2.zero;
                area.offsetMax = Vector2.zero;
            }
        }

        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null)
                return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<StandaloneInputModule>();
        }
    }
}
