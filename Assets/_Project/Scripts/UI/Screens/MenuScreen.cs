using FruitFactory.UI.Localization;
using FruitFactory.UI.Widgets;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FruitFactory.UI.Screens
{
    /// <summary>
    /// Главный экран по макету: логотип, карточки цехов (нажатие — фабрика), «Продолжить / Уровень N», деревянная
    /// панель «Коллекция · Фоны · Настройки», подарок ежедневного бонуса. Фон — иллюстрация меню, если есть,
    /// иначе выбранный фон игры. В альбоме цеха в один ряд, в портрете — 3 + 2.
    /// </summary>
    public sealed class MenuScreen : UiScreen
    {
        private const float TileWidth = 300f;
        private const float TileHeight = 340f;
        private const float Gap = 22f;

        private static readonly Color BackgroundTint = new Color(0.82f, 0.82f, 0.82f, 1f);

        private RectTransform _column;
        private RectTransform _logoBox;
        private Image _logo;
        private TextMeshProUGUI _title;
        private RectTransform[] _rows;
        private RectTransform[] _tiles;
        private Image[] _stationIcons;
        private Image[] _upgradeMarks;
        private TextMeshProUGUI[] _stationNames;
        private TextMeshProUGUI[] _stationStates;
        private TextMeshProUGUI _play;
        private TextMeshProUGUI _collectionLabel;
        private TextMeshProUGUI _backgroundsLabel;
        private TextMeshProUGUI _settingsLabel;
        private RectTransform _bar;
        private Image _giftDot;
        private Image[] _corners;
        private bool _factoryHintShown;

        protected override Color DimColor => new Color(0.24f, 0.16f, 0.11f, 1f);

        protected override void Build()
        {
            var theme = Root.Theme;
            _corners = new Image[4];
            for (var i = 0; i < 4; i++)
            {
                _corners[i] = Ui.Image(Rect, "Leaves" + i, theme.LeavesCorner, Color.white);
                _corners[i].preserveAspect = true;
                var right = i % 2 == 1;
                var bottom = i >= 2;
                var anchor = new Vector2(right ? 1f : 0f, bottom ? 0f : 1f);
                Ui.Place(_corners[i].rectTransform, anchor, new Vector2(420f, 420f),
                    new Vector2(right ? -170f : 170f, bottom ? 170f : -170f));
                _corners[i].rectTransform.localScale = new Vector3(right ? -1f : 1f, bottom ? -1f : 1f, 1f);
                _corners[i].gameObject.SetActive(theme.LeavesCorner != null);
            }

            _column = Ui.Rect(Rect, "Column");
            Ui.Place(_column, new Vector2(0.5f, 0.47f), new Vector2(1000f, 1640f));
            Ui.Column(_column, Gap);

            // Логотип: иллюстрация или деревянная табличка с названием.
            _logoBox = Ui.Height(Ui.Rect(_column, "LogoBox"), 330f);
            _logo = Ui.Image(_logoBox, "Logo", null, Color.white);
            _logo.preserveAspect = true;
            Ui.Stretch(_logo.rectTransform);
            var sign = Ui.Image(_logoBox, "Sign", theme.Ribbon, Color.white);
            Ui.Place(sign.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(860f, 250f));
            _title = Ui.Bold(Ui.Text(sign.transform, "Title", theme.Font, 92f, theme.TitleColor), theme);
            Ui.Stretch(_title.rectTransform, 30f, 16f, 30f, 10f);
            _title.enableAutoSizing = true;
            _title.fontSizeMin = 48f;
            _title.fontSizeMax = 96f;
            _title.lineSpacing = -20f;

            // Цеха.
            var count = Root.Context.Factory.StationCount;
            var grid = Ui.Height(Ui.Rect(_column, "Stations"), TileHeight * 2 + Gap);
            Ui.Column(grid, Gap).childForceExpandWidth = false;
            _rows = new[] { Row(grid, "Row0"), Row(grid, "Row1") };
            _tiles = new RectTransform[count];
            _stationIcons = new Image[count];
            _upgradeMarks = new Image[count];
            _stationNames = new TextMeshProUGUI[count];
            _stationStates = new TextMeshProUGUI[count];
            for (var i = 0; i < count; i++)
                BuildTile(i);

            // «Продолжить / Уровень N».
            var playRow = Ui.Height(Ui.Rect(_column, "PlayRow"), 200f);
            var play = Ui.KitButton(playRow, "Play", theme.ButtonPlay != null ? theme.ButtonPlay : theme.ButtonGreen, theme, 72f,
                () => Root.Context.Level.StartNext(), out _play, theme.IconPlay, 110f);
            var playSize = new Vector2(700f, 200f);
            if (theme.ButtonPlay != null)
            {
                // Иллюстрация с листьями и треугольником не растягивается: ширина — по её пропорциям, свой значок
                // прячем, надпись — между треугольником (до 29 % ширины) и правыми листьями (12 %).
                var art = theme.ButtonPlay.rect;
                playSize.x = Mathf.Min(playSize.y * art.width / art.height, 900f);
                play.image.preserveAspect = true;
                play.transform.Find("Icon").gameObject.SetActive(false);
                _play.rectTransform.anchorMin = new Vector2(0.29f, 0f);
                _play.rectTransform.anchorMax = new Vector2(0.88f, 1f);
                _play.rectTransform.offsetMin = new Vector2(0f, 12f);
                _play.rectTransform.offsetMax = Vector2.zero;
            }

            Ui.Place((RectTransform)play.transform, new Vector2(0.5f, 0.5f), playSize);
            _play.lineSpacing = -14f;

            // Нижняя деревянная панель.
            var barHolder = Ui.Height(Ui.Rect(_column, "BarHolder"), 190f);
            _bar = Ui.Image(barHolder, "Bar", theme.Panel, Color.white).rectTransform;
            Ui.Place(_bar, new Vector2(0.5f, 0.5f), new Vector2(1000f, 190f));
            var barRow = Ui.Stretch(Ui.Rect(_bar, "Row"), 26f, 26f, 26f, 30f);
            Ui.Row(barRow, 20f, true);
            Ui.KitButton(barRow, "Collection", theme.ButtonBrown, theme, 42f, () => Root.Open(Root.Collection),
                out _collectionLabel, theme.IconCollection, 72f);
            Ui.KitButton(barRow, "Backgrounds", theme.ButtonBrown, theme, 42f, () => Root.Open(Root.BackgroundsMenu),
                out _backgroundsLabel, theme.IconBackgrounds, 72f);
            Ui.KitButton(barRow, "Settings", theme.ButtonBrown, theme, 42f, () => Root.Open(Root.Settings),
                out _settingsLabel, theme.IconSettings, 72f);
            foreach (var label in new[] { _collectionLabel, _backgroundsLabel, _settingsLabel })
            {
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.enableAutoSizing = true;
                label.fontSizeMin = 22f;
                label.fontSizeMax = 42f;
            }

            // Подарок: ежедневный бонус.
            var gift = Ui.IconButton(Rect, "Gift", theme.ButtonOrange, theme.IconGift, () => Root.Open(Root.DailyBonus), 0.7f);
            Ui.Place((RectTransform)gift.transform, new Vector2(0f, 1f), new Vector2(140f, 140f), new Vector2(110f, -250f));
            _giftDot = Ui.Image(gift.transform, "Dot", theme.Circle, new Color(0.92f, 0.22f, 0.2f));
            Ui.Place(_giftDot.rectTransform, new Vector2(1f, 1f), new Vector2(40f, 40f), new Vector2(-14f, -14f));

            Root.Localization.Changed += Refresh;
            Root.Context.Economy.CoinsChanged += _ => Refresh();
            Root.Context.Factory.Upgraded += (_, __) => Refresh();
            Root.Backgrounds.Changed += ShowBackground;
            Root.OrientationChanged += Relayout;
            Relayout(Root.IsLandscape);
        }

        private RectTransform Row(RectTransform parent, string name)
        {
            var row = Ui.Height(Ui.Rect(parent, name), TileHeight);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = Gap;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            return row;
        }

        private void BuildTile(int i)
        {
            var theme = Root.Theme;
            var tile = Ui.Image(_rows[0], "Station" + i, theme.Card, Color.white, true);
            tile.rectTransform.sizeDelta = new Vector2(TileWidth, TileHeight);
            tile.gameObject.AddComponent<Button>().onClick.AddListener(() => Root.Open(Root.Factory));
            _tiles[i] = tile.rectTransform;
            _stationIcons[i] = Ui.Image(tile.transform, "Icon", null, Color.white);
            _stationIcons[i].preserveAspect = true;
            Ui.Place(_stationIcons[i].rectTransform, new Vector2(0.5f, 1f), new Vector2(220f, 220f), new Vector2(0f, -128f));
            _stationNames[i] = Ui.Text(tile.transform, "Name", theme.Heavy, 38f, theme.DarkText);
            Ui.Place(_stationNames[i].rectTransform, new Vector2(0.5f, 0f), new Vector2(TileWidth - 20f, 50f), new Vector2(0f, 82f));
            _stationNames[i].enableAutoSizing = true;
            _stationNames[i].fontSizeMin = 26f;
            _stationNames[i].fontSizeMax = 38f;
            _stationStates[i] = Ui.Text(tile.transform, "State", theme.Font, 30f, theme.MutedText);
            Ui.Place(_stationStates[i].rectTransform, new Vector2(0.5f, 0f), new Vector2(TileWidth - 20f, 40f), new Vector2(0f, 42f));
            _upgradeMarks[i] = Ui.Image(tile.transform, "Up", theme.IconUp, Color.white);
            Ui.Place(_upgradeMarks[i].rectTransform, new Vector2(1f, 1f), new Vector2(74f, 74f), new Vector2(-18f, -18f));
        }

        /// <summary>Альбом — цеха в один ряд и колонка шире; портрет — 3 + 2.</summary>
        private void Relayout(bool landscape)
        {
            var perRow = landscape ? _tiles.Length : 3;
            for (var i = 0; i < _tiles.Length; i++)
                _tiles[i].SetParent(_rows[i < perRow ? 0 : 1], false);
            _rows[1].gameObject.SetActive(_tiles.Length > perRow);
            var stations = _column.Find("Stations") as RectTransform;
            Ui.Height(stations, _tiles.Length > perRow ? TileHeight * 2 + Gap : TileHeight);
            Ui.Height(_logoBox, landscape ? 380f : 420f);
            _column.sizeDelta = new Vector2(landscape ? 1760f : 1000f, landscape ? 1500f : 1730f);
            _bar.sizeDelta = new Vector2(landscape ? 1400f : 1000f, 190f);
            ShowBackground();
        }

        protected override void OnShow()
        {
            Refresh();
            ShowBackground();
            ShowFactoryHint();
        }

        /// <summary>Иллюстрация меню, если есть; иначе выбранный фон игры, притемнённый.</summary>
        private void ShowBackground()
        {
            if (DimImage == null)
                return;
            var theme = Root.Theme;
            var art = Root.IsLandscape ? theme.MenuBackgroundLandscape : theme.MenuBackgroundPortrait;
            if (art != null)
            {
                DimImage.sprite = art;
                DimImage.type = Image.Type.Simple;
                DimImage.preserveAspect = false;
                DimImage.color = Color.white;
                return;
            }

            var backgrounds = Root.Backgrounds;
            if (backgrounds.Count == 0)
                return;
            DimImage.sprite = backgrounds.Entry(backgrounds.Selected).tile;
            DimImage.type = Image.Type.Tiled;
            DimImage.pixelsPerUnitMultiplier = 0.8f;
            DimImage.color = BackgroundTint;
        }

        /// <summary>Обучение фабрике: первый раз, когда хватает на первое улучшение, — подсказка тостом.</summary>
        private void ShowFactoryHint()
        {
            var factory = Root.Context.Factory;
            if (_factoryHintShown || factory.Purchases > 0)
                return;
            for (var i = 0; i < factory.StationCount; i++)
            {
                if (!factory.CanUpgrade(i))
                    continue;
                _factoryHintShown = true;
                Root.Toast.Show(Root.Localization.Get(LocKeys.TutorialFactory));
                return;
            }
        }

        private void Refresh()
        {
            var loc = Root.Localization;
            var ctx = Root.Context;
            var theme = Root.Theme;
            var logo = loc.Current == Language.En ? theme.LogoEn : theme.LogoRu;
            _logo.sprite = logo;
            _logo.gameObject.SetActive(logo != null);
            _title.transform.parent.gameObject.SetActive(logo == null);
            _title.text = loc.Get(LocKeys.MenuTitle);

            var head = loc.Get(ctx.Level.CanContinue ? LocKeys.MenuContinueShort : LocKeys.MenuPlayShort);
            // Подпись уровня — основным (полужирным) шрифтом, как на макете кнопки.
            _play.text = $"{head}\n<font=\"{theme.Font.name}\"><size=62%>{loc.Format(LocKeys.HudLevel, ctx.Progress.level)}</size></font>";
            _collectionLabel.text = loc.Get(LocKeys.MenuCollection);
            _backgroundsLabel.text = loc.Get(LocKeys.MenuBackgrounds);
            _settingsLabel.text = loc.Get(LocKeys.MenuSettings);

            var factory = ctx.Factory;
            for (var i = 0; i < _stationNames.Length; i++)
            {
                var station = factory.Station(i);
                var level = factory.LevelOf(i);
                _stationNames[i].text = loc.Get(LocKeys.Station(station.id));
                _stationStates[i].text = level == 0
                    ? loc.Get(LocKeys.FactoryClosed)
                    : loc.Format(LocKeys.FactoryLevel, level, station.MaxLevel);
                _stationIcons[i].sprite = StationSprite(station, level);
                _upgradeMarks[i].gameObject.SetActive(factory.CanUpgrade(i));
            }

            _giftDot.gameObject.SetActive(Root.Daily.CanClaim);
        }
    }
}
