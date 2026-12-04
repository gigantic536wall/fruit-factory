using FruitFactory.UI.Localization;
using FruitFactory.UI.Widgets;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FruitFactory.UI.Screens
{
    /// <summary>
    /// Ходы кончились: сколько заказов осталось, «+5 ходов за рекламу» (до 2 раз за попытку), «Заново» бесплатно
    /// рядом (пункт 4.5.2), «Меню». «Заново» и «Меню» — логические паузы для interstitial.
    /// </summary>
    public sealed class OutOfMovesScreen : UiScreen
    {
        private TextMeshProUGUI _title;
        private TextMeshProUGUI _ordersLeft;
        private TextMeshProUGUI _extraLabel;
        private TextMeshProUGUI _retryLabel;
        private TextMeshProUGUI _menuLabel;
        private Button _extra;

        protected override void Build()
        {
            var theme = Root.Theme;
            var content = Window(900f, 980f, out _title, coins: false, close: false);
            Ui.Column(content, 22f);
            var box = Ui.Height(Ui.Image(content, "Orders", theme.Card, Color.white).rectTransform, 200f);
            _ordersLeft = Ui.Text(box, "Text", theme.Heavy, 50f, theme.DarkText);
            Ui.Stretch(_ordersLeft.rectTransform, 20f, 10f, 20f, 10f);
            _extra = Ui.Height(Ui.KitButton(content, "Extra", theme.ButtonOrange, theme, 48f, TakeExtra, out _extraLabel,
                theme.IconAd, 76f), 150f);
            Ui.Height(Ui.KitButton(content, "Retry", theme.ButtonGreen, theme, 58f,
                () => AfterInterstitial(Root.Context.Level.Restart), out _retryLabel), 160f);
            Ui.Height(Ui.KitButton(content, "Menu", theme.ButtonBrown, theme, 50f,
                () => AfterInterstitial(Root.Context.Level.ShowMenu), out _menuLabel, theme.IconBack, 64f), 140f);
            Root.Localization.Changed += Refresh;
        }

        protected override void OnShow() => Refresh();

        private void TakeExtra()
        {
            Root.Ads.TryShowRewarded(Root.Offers.ExtraMoves, granted =>
            {
                Root.OnRewardedDone(granted);
                if (IsOpen)
                    Refresh();
            });
        }

        /// <summary>«Заново» и «Меню» — логические паузы: здесь может быть interstitial (раздел 14).</summary>
        private void AfterInterstitial(System.Action next) =>
            Root.Ads.ShowInterstitial(Root.Context.Level.Setup.Level, next);

        private void Refresh()
        {
            var loc = Root.Localization;
            var orders = Root.Context.Level.Orders;
            _title.text = loc.Get(LocKeys.LoseTitle);
            _ordersLeft.text = loc.Format(LocKeys.LoseOrdersLeft, orders.Total - orders.Completed);
            _extraLabel.text = loc.Format(LocKeys.LoseExtraMoves, Root.Offers.ExtraMoves.Amount);
            _extra.interactable = Root.Offers.ExtraMoves.IsAvailable && !Root.Ads.IsShowing;
            _retryLabel.text = loc.Get(LocKeys.LoseRetry);
            _menuLabel.text = loc.Get(LocKeys.LoseMenu);
        }
    }
}
