using FruitFactory.UI.Localization;
using FruitFactory.UI.Widgets;
using TMPro;
using UnityEngine;

namespace FruitFactory.UI.Hud
{
    /// <summary>
    /// Верхняя полоса как на макете: табличка «★ Уровень N» слева, плашка монет и кнопка паузы (настройки) справа.
    /// Ходы показывает ящик, заказы — карточки у поля.
    /// </summary>
    public sealed class HudView
    {
        private const float BarHeight = 150f;

        private readonly UIRoot _root;
        private readonly TextMeshProUGUI _level;

        public HudView(UIRoot root, RectTransform parent)
        {
            _root = root;
            var theme = root.Theme;
            var bar = Ui.Rect(parent, "TopBar");
            bar.anchorMin = new Vector2(0f, 1f);
            bar.anchorMax = new Vector2(1f, 1f);
            bar.pivot = new Vector2(0.5f, 1f);
            bar.sizeDelta = new Vector2(0f, BarHeight);
            bar.anchoredPosition = Vector2.zero;

            var badge = Ui.Image(bar, "Level", theme.Ribbon, Color.white);
            Ui.Place(badge.rectTransform, new Vector2(0f, 0.5f), new Vector2(380f, 110f), new Vector2(214f, 0f));
            var star = Ui.Image(badge.transform, "Star", theme.IconStar, Color.white);
            star.preserveAspect = true;
            Ui.Place(star.rectTransform, new Vector2(0f, 0.5f), new Vector2(84f, 84f), new Vector2(60f, 2f));
            _level = Ui.Bold(Ui.Text(badge.transform, "Text", theme.Font, 46f, theme.LightText), theme);
            Ui.Stretch(_level.rectTransform, 100f, 8f, 18f, 4f);
            _level.textWrappingMode = TextWrappingModes.NoWrap;
            _level.enableAutoSizing = true;
            _level.fontSizeMin = 28f;
            _level.fontSizeMax = 46f;

            new CoinPill(root, bar, new Vector2(1f, 0.5f), new Vector2(280f, 92f), new Vector2(-330f, 0f));

            var pause = Ui.IconButton(bar, "Pause", theme.ButtonBrown, theme.IconPause, OpenSettings);
            Ui.Place((RectTransform)pause.transform, new Vector2(1f, 0.5f), new Vector2(116f, 116f), new Vector2(-84f, 0f));

            root.Localization.Changed += Refresh;
            Refresh();
        }

        public void Dispose() => _root.Localization.Changed -= Refresh;

        public void Refresh()
        {
            var level = _root.Context.Level;
            var number = level.State == Gameplay.Level.LevelState.Menu || level.Setup == null
                ? _root.Context.Progress.level
                : level.Setup.Level;
            _level.text = _root.Localization.Format(LocKeys.HudLevel, number);
        }

        private void OpenSettings() => _root.Open(_root.Settings);
    }
}
