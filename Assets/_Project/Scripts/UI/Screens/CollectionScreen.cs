using FruitFactory.UI.Localization;
using FruitFactory.UI.Widgets;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FruitFactory.UI.Screens
{
    /// <summary>
    /// Коллекция по макету: карточки фруктов 5 × 2 — фрукт (или силуэт), название и счётчик «12/50» с полоской;
    /// собранная карточка зелёная. Ниже — подсказка, сколько видов открыто и что даёт полная карточка.
    /// </summary>
    public sealed class CollectionScreen : UiScreen
    {
        private const float CardWidth = 172f;
        private const float CardHeight = 300f;
        private const float BarWidth = 136f;
        private const float BarHeight = 22f;
        private const float BarSlice = 4f;

        private TextMeshProUGUI _title;
        private TextMeshProUGUI _hint;
        private Image[] _cards;
        private Image[] _icons;
        private TextMeshProUGUI[] _names;
        private TextMeshProUGUI[] _counts;
        private RectTransform[] _bars;

        protected override void Build()
        {
            var theme = Root.Theme;
            var max = Root.Context.Config.Chain.MaxLevel;
            var content = Window(1040f, 1180f, out _title);
            Ui.Column(content, 24f);

            var grid = Ui.Height(Ui.Rect(content, "Grid"), CardHeight * 2 + 24f);
            var layout = grid.gameObject.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(CardWidth, CardHeight);
            layout.spacing = new Vector2(14f, 24f);
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 5;

            _cards = new Image[max];
            _icons = new Image[max];
            _names = new TextMeshProUGUI[max];
            _counts = new TextMeshProUGUI[max];
            _bars = new RectTransform[max];
            for (var i = 0; i < max; i++)
            {
                _cards[i] = Ui.Image(grid, "Fruit" + (i + 1), theme.Card, Color.white);
                _icons[i] = Ui.Image(_cards[i].transform, "Icon", null, Color.white);
                _icons[i].preserveAspect = true;
                Ui.Place(_icons[i].rectTransform, new Vector2(0.5f, 1f), new Vector2(136f, 136f), new Vector2(0f, -86f));
                _names[i] = Ui.Text(_cards[i].transform, "Name", theme.Heavy, 28f, theme.DarkText);
                _names[i].enableAutoSizing = true;
                _names[i].fontSizeMin = 20f;
                _names[i].fontSizeMax = 28f;
                Ui.Place(_names[i].rectTransform, new Vector2(0.5f, 0f), new Vector2(CardWidth - 12f, 40f), new Vector2(0f, 104f));
                _counts[i] = Ui.Text(_cards[i].transform, "Count", theme.Font, 26f, theme.MutedText);
                Ui.Place(_counts[i].rectTransform, new Vector2(0.5f, 0f), new Vector2(CardWidth - 12f, 34f), new Vector2(0f, 64f));
                var track = Ui.Image(_cards[i].transform, "Track", theme.Pill, Color.white);
                Ui.Place(track.rectTransform, new Vector2(0.5f, 0f), new Vector2(BarWidth, BarHeight), new Vector2(0f, 30f));
                var fill = Ui.Image(track.transform, "Fill", theme.ButtonGreen, Color.white);
                // Полоска ниже рамки спрайта (44 px): мельче рамка, иначе края слипаются и заливка вылезает.
                track.pixelsPerUnitMultiplier = BarSlice;
                fill.pixelsPerUnitMultiplier = BarSlice;
                _bars[i] = fill.rectTransform;
                _bars[i].anchorMin = new Vector2(0f, 0f);
                _bars[i].anchorMax = new Vector2(0f, 1f);
                _bars[i].pivot = new Vector2(0f, 0.5f);
                _bars[i].offsetMin = Vector2.zero;
                _bars[i].offsetMax = Vector2.zero;
            }

            var info = Ui.Height(Ui.Image(content, "Info", theme.Pill, Color.white).rectTransform, 190f);
            _hint = Ui.Bold(Ui.Text(info, "Hint", theme.Font, 34f, theme.LightText), theme);
            Ui.Stretch(_hint.rectTransform, 30f, 16f, 30f, 16f);
            _hint.fontStyle = FontStyles.Normal;

            Root.Localization.Changed += Refresh;
        }

        protected override void OnShow() => Refresh();

        private void Refresh()
        {
            var loc = Root.Localization;
            var collection = Root.Context.Collection;
            var chain = Root.Context.Config.Chain;
            _title.text = loc.Get(LocKeys.CollectionTitle);
            _hint.text = loc.Format(LocKeys.CollectionHint, collection.CountDiscovered(), collection.MaxLevel,
                collection.Goal);
            for (var i = 0; i < _icons.Length; i++)
            {
                var fruit = chain.Get(i + 1);
                var found = collection.IsDiscovered(i + 1);
                var count = collection.Collected(i + 1);
                var done = count >= collection.Goal;
                _icons[i].sprite = found ? fruit.sprite : fruit.silhouette;
                _names[i].text = found ? loc.Get(LocKeys.Fruit(fruit.id)) : "?";
                _counts[i].text = $"{count}/{collection.Goal}";
                _counts[i].color = done ? Root.Theme.PrimaryColor : Root.Theme.MutedText;
                // Хоть один фрукт — заливка не уже своей высоты (круглый кончик), ноль — заливки нет.
                _bars[i].gameObject.SetActive(count > 0);
                _bars[i].sizeDelta = new Vector2(Mathf.Clamp(BarWidth * count / collection.Goal, BarHeight, BarWidth), 0f);
                _cards[i].color = done ? new Color(0.85f, 1f, 0.8f) : Color.white;
            }
        }
    }
}
