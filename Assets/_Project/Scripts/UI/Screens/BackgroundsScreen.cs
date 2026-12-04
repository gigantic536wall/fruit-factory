using FruitFactory.Gameplay.Cosmetics;
using FruitFactory.UI.Localization;
using FruitFactory.UI.Widgets;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FruitFactory.UI.Screens
{
    /// <summary>
    /// «Выбор фона» по макету: карточки 3 × 2 — превью, название и зелёная кнопка «Выбрать» / «Выбрано» /
    /// монета + цена / значок рекламы + «a/b». Выбранная карточка отмечена галочкой.
    /// </summary>
    public sealed class BackgroundsScreen : UiScreen
    {
        private const float CardWidth = 292f;
        private const float CardHeight = 360f;

        private TextMeshProUGUI _title;
        private TextMeshProUGUI[] _names;
        private TextMeshProUGUI[] _actionLabels;
        private Image[] _actionIcons;
        private Button[] _actions;
        private Image[] _checks;
        private Image[] _cards;

        private BackgroundService Backgrounds => Root.Backgrounds;

        protected override void Build()
        {
            var theme = Root.Theme;
            var count = Backgrounds.Count;
            var content = Window(1040f, 1120f, out _title);
            var grid = content.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(CardWidth, CardHeight);
            grid.spacing = new Vector2(20f, 24f);
            grid.childAlignment = TextAnchor.MiddleCenter;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;

            _names = new TextMeshProUGUI[count];
            _actionLabels = new TextMeshProUGUI[count];
            _actionIcons = new Image[count];
            _actions = new Button[count];
            _checks = new Image[count];
            _cards = new Image[count];
            for (var i = 0; i < count; i++)
            {
                var index = i;
                _cards[i] = Ui.Image(content, "Background" + i, theme.Card, Color.white);
                var frame = Ui.Image(_cards[i].transform, "Frame", theme.Pill, Color.white);
                Ui.Stretch(frame.rectTransform, 14f, 152f, 14f, 14f);
                // Скругление рамки меньше отступа превью — углы картинки не торчат за рамку.
                frame.pixelsPerUnitMultiplier = 4f;
                var preview = Ui.Image(frame.transform, "Preview", Backgrounds.Entry(i).tile, Color.white);
                preview.type = Image.Type.Tiled;
                preview.pixelsPerUnitMultiplier = 1.8f;
                Ui.Stretch(preview.rectTransform, 8f, 8f, 8f, 8f);
                _names[i] = Ui.Text(_cards[i].transform, "Name", theme.Heavy, 34f, theme.DarkText);
                _names[i].enableAutoSizing = true;
                _names[i].fontSizeMin = 24f;
                _names[i].fontSizeMax = 34f;
                Ui.Stretch(_names[i].rectTransform, 10f, 100f, 10f, 208f);
                _actions[i] = Ui.KitButton(_cards[i].transform, "Action", theme.ButtonGreen, theme, 38f, () => Act(index),
                    out _actionLabels[i], theme.IconCoin, 56f);
                _actionIcons[i] = _actions[i].transform.Find("Icon").GetComponent<Image>();
                Ui.Stretch((RectTransform)_actions[i].transform, 16f, 14f, 16f, 262f);
                _checks[i] = Ui.Image(_cards[i].transform, "Check", theme.Check, Color.white);
                Ui.Place(_checks[i].rectTransform, new Vector2(1f, 1f), new Vector2(76f, 76f), new Vector2(-14f, -14f));
            }

            Root.Localization.Changed += Refresh;
            Backgrounds.Changed += () => { if (IsOpen) Refresh(); };
        }

        protected override void OnShow() => Refresh();

        private void Act(int index)
        {
            var backgrounds = Backgrounds;
            if (backgrounds.IsOwned(index))
            {
                backgrounds.Select(index);
                return;
            }

            if (backgrounds.Entry(index).price > 0)
            {
                if (backgrounds.TryBuy(index))
                    ToastUnlocked(index);
                else
                    Root.Toast.Show(Root.Localization.Get(LocKeys.ToastNoCoins));
                return;
            }

            var offer = Root.BackgroundOffer;
            offer.Target = index;
            Root.Ads.TryShowRewarded(offer, granted =>
            {
                Root.OnRewardedDone(granted);
                if (granted && backgrounds.IsOwned(index))
                    ToastUnlocked(index);
                if (IsOpen)
                    Refresh();
            });
        }

        private void ToastUnlocked(int index) =>
            Root.Toast.Show(Root.Localization.Format(LocKeys.ToastBackground,
                Root.Localization.Get(LocKeys.Background(Backgrounds.Entry(index).id))));

        private void Refresh()
        {
            var loc = Root.Localization;
            var theme = Root.Theme;
            var backgrounds = Backgrounds;
            _title.text = loc.Get(LocKeys.BackgroundsTitle);
            for (var i = 0; i < _names.Length; i++)
            {
                var entry = backgrounds.Entry(i);
                var selected = backgrounds.Selected == i;
                var owned = backgrounds.IsOwned(i);
                _names[i].text = loc.Get(LocKeys.Background(entry.id));
                _checks[i].gameObject.SetActive(selected);
                _cards[i].color = selected ? new Color(0.85f, 1f, 0.8f) : Color.white;

                Sprite icon = null;
                string label;
                if (selected)
                    label = loc.Get(LocKeys.BackgroundsSelected);
                else if (owned)
                    label = loc.Get(LocKeys.BackgroundsSelect);
                else if (entry.price > 0)
                {
                    label = entry.price.ToString();
                    icon = theme.IconCoin;
                }
                else
                {
                    label = $"{backgrounds.AdViews(i)}/{entry.adViews}";
                    icon = theme.IconAd;
                }

                _actionLabels[i].text = label;
                _actionIcons[i].sprite = icon;
                _actionIcons[i].gameObject.SetActive(icon != null);
                _actionLabels[i].rectTransform.offsetMin = new Vector2(icon != null ? 86f : 16f, 16f);
                _actions[i].image.sprite = owned ? theme.ButtonGreen : entry.price > 0 ? theme.ButtonGreen : theme.ButtonOrange;
                _actions[i].interactable = !selected && !Root.Ads.IsShowing;
            }
        }
    }
}
