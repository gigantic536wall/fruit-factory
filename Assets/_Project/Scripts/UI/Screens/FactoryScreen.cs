using System.Text;
using FruitFactory.Gameplay.Data;
using FruitFactory.UI.Localization;
using FruitFactory.UI.Widgets;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FruitFactory.UI.Screens
{
    /// <summary>
    /// Фабрика: цеха — иконка, уровень, что даёт следующий уровень, кнопка с ценой (серая, если не хватает монет).
    /// Покупка — FactoryService.TryUpgrade; тост с новым рецептом или уровнем цеха. Иллюстрация цехов — в Ф9.
    /// </summary>
    public sealed class FactoryScreen : UiScreen
    {
        private const float RowHeight = 218f;

        private TextMeshProUGUI _title;
        private TextMeshProUGUI[] _names;
        private TextMeshProUGUI[] _levels;
        private Image[] _icons;
        private TextMeshProUGUI[] _effects;
        private TextMeshProUGUI[] _buttonLabels;
        private Image[] _buttonIcons;
        private Button[] _buttons;

        protected override void Build()
        {
            var theme = Root.Theme;
            var factory = Root.Context.Factory;
            var count = factory.StationCount;
            var content = Window(1040f, 360f + count * (RowHeight + 16f), out _title);
            Ui.Column(content, 16f);

            _names = new TextMeshProUGUI[count];
            _levels = new TextMeshProUGUI[count];
            _icons = new Image[count];
            _effects = new TextMeshProUGUI[count];
            _buttonLabels = new TextMeshProUGUI[count];
            _buttonIcons = new Image[count];
            _buttons = new Button[count];
            for (var i = 0; i < count; i++)
            {
                var index = i;
                var row = Ui.Height(Ui.Image(content, "Station" + i, theme.Card, Color.white), RowHeight);
                _icons[i] = Ui.Image(row.transform, "Icon", null, Color.white);
                _icons[i].preserveAspect = true;
                Ui.Place(_icons[i].rectTransform, new Vector2(0f, 0.5f), new Vector2(184f, 184f), new Vector2(110f, 0f));
                _names[i] = Ui.Text(row.transform, "Name", theme.Heavy, 44f, theme.DarkText, TextAlignmentOptions.BottomLeft);
                Ui.Stretch(_names[i].rectTransform, 220f, 128f, 300f, 22f);
                _levels[i] = Ui.Text(row.transform, "Level", theme.Font, 30f, theme.MutedText, TextAlignmentOptions.TopLeft);
                Ui.Stretch(_levels[i].rectTransform, 220f, 92f, 300f, 92f);
                _effects[i] = Ui.Text(row.transform, "Effect", theme.Font, 30f, theme.DarkText, TextAlignmentOptions.TopLeft);
                Ui.Stretch(_effects[i].rectTransform, 220f, 12f, 300f, 130f);
                _buttons[i] = Ui.KitButton(row.transform, "Upgrade", theme.ButtonGreen, theme, 44f, () => Upgrade(index),
                    out _buttonLabels[i], theme.IconCoin, 64f);
                _buttonIcons[i] = _buttons[i].transform.Find("Icon").GetComponent<Image>();
                Ui.Place((RectTransform)_buttons[i].transform, new Vector2(1f, 0.5f), new Vector2(250f, 120f), new Vector2(-148f, 0f));
            }

            Root.Localization.Changed += Refresh;
            Root.Context.Economy.CoinsChanged += _ => { if (IsOpen) Refresh(); };
        }

        protected override void OnShow() => Refresh();

        private void Upgrade(int station)
        {
            var factory = Root.Context.Factory;
            var loc = Root.Localization;
            if (!factory.TryUpgrade(station))
            {
                Root.Toast.Show(loc.Get(LocKeys.ToastNoCoins));
                return;
            }

            var data = factory.Station(station);
            var level = factory.LevelOf(station);
            var recipes = NewRecipes(level, data);
            Root.Toast.Show(recipes.Length > 0
                ? loc.Format(LocKeys.ToastNewRecipe, recipes)
                : loc.Format(LocKeys.ToastUpgraded, loc.Get(LocKeys.Station(data.id)), level));
            Refresh();
        }

        /// <summary>Рецепты, которые открыл этот уровень Сокового цеха («Морс, Цитрусовый сок»).</summary>
        private string NewRecipes(int level, StationData station)
        {
            var tier = 0;
            foreach (var effect in station.tiers[level - 1].effects)
                if (effect.kind == StationEffectKind.RecipeTier)
                    tier = (int)effect.value;
            if (tier == 0)
                return string.Empty;

            var sb = new StringBuilder();
            foreach (var recipe in Root.Context.Config.Recipes.recipes)
            {
                if (recipe == null || recipe.unlockTier != tier)
                    continue;
                if (sb.Length > 0)
                    sb.Append(", ");
                sb.Append(Root.Localization.Get(LocKeys.Recipe(recipe.id)));
            }

            return sb.ToString();
        }

        private void Refresh()
        {
            var loc = Root.Localization;
            var theme = Root.Theme;
            var factory = Root.Context.Factory;
            _title.text = loc.Get(LocKeys.FactoryTitle);
            for (var i = 0; i < _names.Length; i++)
            {
                var station = factory.Station(i);
                var level = factory.LevelOf(i);
                var maxed = level >= station.MaxLevel;
                _names[i].text = loc.Get(LocKeys.Station(station.id));
                _levels[i].text = level == 0
                    ? loc.Get(LocKeys.FactoryClosed)
                    : loc.Format(LocKeys.FactoryLevel, level, station.MaxLevel);
                _icons[i].sprite = StationSprite(station, level);
                _effects[i].text = maxed ? Describe(station, level) : Describe(station, level + 1);
                _buttonLabels[i].text = maxed ? loc.Get(LocKeys.FactoryMax) : factory.NextPrice.ToString();
                _buttonIcons[i].gameObject.SetActive(!maxed);
                _buttonLabels[i].rectTransform.offsetMin = new Vector2(maxed ? 16f : 96f, 16f);
                _buttons[i].image.sprite = factory.CanUpgrade(i) ? theme.ButtonGreen : theme.ButtonGray;
                _buttons[i].interactable = factory.CanUpgrade(i);
            }
        }

        /// <summary>Эффекты уровня цеха текстом: «Крупный фрукт из ящика: 25%».</summary>
        private string Describe(StationData station, int level)
        {
            var loc = Root.Localization;
            var sb = new StringBuilder();
            foreach (var effect in station.tiers[level - 1].effects)
            {
                if (sb.Length > 0)
                    sb.Append('\n');
                switch (effect.kind)
                {
                    case StationEffectKind.CrateP2:
                        sb.Append(loc.Format(LocKeys.EffectCrate, Mathf.RoundToInt(effect.value * 100f)));
                        break;
                    case StationEffectKind.CrateP3:
                        sb.Append(loc.Format(LocKeys.EffectCrate3, Mathf.RoundToInt(effect.value * 100f)));
                        break;
                    case StationEffectKind.StartMoves:
                        sb.Append(loc.Format(LocKeys.EffectMoves, (int)effect.value));
                        break;
                    case StationEffectKind.RecipeTier:
                        var shares = Root.Context.Config.Rules.recipeShareByTier;
                        var tier = Mathf.Clamp((int)effect.value, 0, shares.Length - 1);
                        sb.Append(loc.Format(LocKeys.EffectRecipes, Mathf.RoundToInt(shares[tier] * 100f)));
                        break;
                    case StationEffectKind.OrderBonus:
                        sb.Append(loc.Format(LocKeys.EffectBonus, Mathf.RoundToInt(effect.value * 100f)));
                        break;
                    case StationEffectKind.FruitHp:
                        sb.Append(loc.Format(LocKeys.EffectFruitHp, (int)effect.value));
                        break;
                }
            }

            return sb.ToString();
        }
    }
}
