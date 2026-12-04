using FruitFactory.UI.Localization;
using FruitFactory.UI.Widgets;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FruitFactory.UI.Screens
{
    /// <summary>
    /// Карточка уровня: «Уровень N» на ленте, заказы иконками фруктов, ходы крупно, «+3 хода» за рекламу
    /// (раз за попытку), «Начать». Сложный уровень помечен красной строкой.
    /// </summary>
    public sealed class LevelIntroScreen : UiScreen
    {
        private const int MaxOrderIcons = 6;

        private TextMeshProUGUI _title;
        private TextMeshProUGUI _hard;
        private TextMeshProUGUI _ordersLabel;
        private TextMeshProUGUI _movesLabel;
        private TextMeshProUGUI _moves;
        private TextMeshProUGUI _bonusLabel;
        private TextMeshProUGUI _startLabel;
        private Image[] _orderIcons;
        private Button _bonus;

        protected override void Build()
        {
            var theme = Root.Theme;
            var content = Window(900f, 1060f, out _title, coins: false, close: false);
            Ui.Column(content, 18f);
            _hard = Ui.Height(Ui.Bold(Ui.Text(content, "Hard", theme.Font, 44f, new Color(1f, 0.45f, 0.4f)), theme), 60f);
            _ordersLabel = Ui.Height(Ui.Text(content, "OrdersLabel", theme.Font, 40f, theme.MutedText), 56f);

            var orders = Ui.Height(Ui.Image(content, "Orders", theme.Card, Color.white).rectTransform, 160f);
            var row = Ui.Stretch(Ui.Rect(orders, "Row"), 20f, 16f, 20f, 16f);
            Ui.Row(row, 12f, false);
            _orderIcons = new Image[MaxOrderIcons];
            for (var i = 0; i < MaxOrderIcons; i++)
            {
                _orderIcons[i] = Ui.Image(row, "Order" + i, null, Color.white);
                _orderIcons[i].preserveAspect = true;
                _orderIcons[i].rectTransform.sizeDelta = new Vector2(120f, 120f);
            }

            var movesBox = Ui.Height(Ui.Rect(content, "Moves"), 150f);
            _movesLabel = Ui.Text(movesBox, "Label", theme.Font, 44f, theme.DarkText, TextAlignmentOptions.Right);
            Ui.Stretch(_movesLabel.rectTransform, 0f, 0f, 440f, 0f);
            _moves = Ui.Bold(Ui.Text(movesBox, "Value", theme.Font, 110f, theme.TitleColor, TextAlignmentOptions.Left), theme);
            Ui.Stretch(_moves.rectTransform, 430f, 0f, 0f, 0f);

            _bonus = Ui.Height(Ui.KitButton(content, "Bonus", theme.ButtonOrange, theme, 44f, TakeBonus, out _bonusLabel,
                theme.IconAd, 76f), 130f);
            Ui.Height(Ui.KitButton(content, "Start", theme.ButtonGreen, theme, 64f, () => Root.Context.Level.Begin(),
                out _startLabel, theme.IconPlay, 80f), 170f);
            Root.Localization.Changed += Refresh;
        }

        protected override void OnShow() => Refresh();

        private void TakeBonus()
        {
            Root.Ads.TryShowRewarded(Root.Offers.StartMoves, granted =>
            {
                Root.OnRewardedDone(granted);
                Refresh();
            });
            Refresh();
        }

        private void Refresh()
        {
            var level = Root.Context.Level;
            var setup = level.Setup;
            if (setup == null)
                return;
            var loc = Root.Localization;
            _title.text = loc.Format(LocKeys.IntroTitle, setup.Level);
            _hard.text = loc.Get(LocKeys.IntroHard);
            _hard.gameObject.SetActive(setup.Hard);
            _ordersLabel.text = loc.Format(LocKeys.IntroOrders, level.Orders.Total);
            _movesLabel.text = loc.Get(LocKeys.IntroMovesLabel);
            _moves.text = Root.Context.Moves.Left.ToString();
            _bonusLabel.text = loc.Format(LocKeys.IntroBonusMoves, Root.Offers.StartMoves.Amount);
            _bonus.interactable = Root.Offers.StartMoves.IsAvailable && !Root.Ads.IsShowing;
            _startLabel.text = loc.Get(LocKeys.IntroStart);

            // Первые заказы иконками: что предстоит собрать.
            var chain = Root.Context.Config.Chain;
            var shown = 0;
            foreach (var order in level.Orders.Slots)
            {
                if (order == null)
                    continue;
                for (var part = 0; part < order.Count && shown < MaxOrderIcons; part++)
                {
                    var fruit = chain.Get(order.LevelAt(part));
                    _orderIcons[shown].sprite = fruit != null ? fruit.sprite : null;
                    _orderIcons[shown].gameObject.SetActive(true);
                    shown++;
                }
            }

            for (var i = shown; i < MaxOrderIcons; i++)
                _orderIcons[i].gameObject.SetActive(false);
        }
    }
}
