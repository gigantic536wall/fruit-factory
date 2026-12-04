using FruitFactory.UI.Localization;
using FruitFactory.UI.Widgets;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FruitFactory.UI.Screens
{
    /// <summary>
    /// Победа: три звезды, монеты за уровень крупно, «×2 за рекламу» (раз за уровень, если заработано ≥ 20),
    /// «Дальше» — на главный экран через возможный interstitial (раздел 14).
    /// </summary>
    public sealed class WonScreen : UiScreen
    {
        private TextMeshProUGUI _title;
        private TextMeshProUGUI _reward;
        private TextMeshProUGUI _doubleLabel;
        private TextMeshProUGUI _nextLabel;
        private Button _double;
        private int _shown;

        protected override void Build()
        {
            var theme = Root.Theme;
            var content = Window(900f, 980f, out _title, coins: false, close: false);
            Ui.Column(content, 20f);

            var stars = Ui.Height(Ui.Rect(content, "Stars"), 200f);
            Ui.Row(stars, 10f, false);
            for (var i = 0; i < 3; i++)
            {
                var star = Ui.Image(stars, "Star" + i, theme.IconStar, Color.white);
                star.preserveAspect = true;
                star.rectTransform.sizeDelta = i == 1 ? new Vector2(190f, 190f) : new Vector2(150f, 150f);
            }

            var reward = Ui.Height(Ui.Image(content, "Reward", theme.Pill, Color.white).rectTransform, 150f);
            var coin = Ui.Image(reward, "Coin", theme.IconCoin, Color.white);
            coin.preserveAspect = true;
            Ui.Place(coin.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(120f, 120f), new Vector2(-160f, 0f));
            _reward = Ui.Bold(Ui.Text(reward, "Value", theme.Font, 84f, theme.TitleColor, TextAlignmentOptions.Left), theme);
            Ui.Stretch(_reward.rectTransform, 340f, 0f, 20f, 6f);

            _double = Ui.Height(Ui.KitButton(content, "Double", theme.ButtonOrange, theme, 48f, TakeDouble, out _doubleLabel,
                theme.IconAd, 76f), 140f);
            Ui.Height(Ui.KitButton(content, "Next", theme.ButtonGreen, theme, 64f, Next, out _nextLabel, theme.IconPlay, 80f),
                170f);
            Root.Localization.Changed += Refresh;
        }

        protected override void OnShow()
        {
            _shown = Root.Context.Level.LastReward;
            Refresh();
        }

        private void TakeDouble()
        {
            var offer = Root.Offers.DoubleCoins;
            var extra = Root.Context.Level.LastReward * (offer.Multiplier - 1);
            Root.Ads.TryShowRewarded(offer, granted =>
            {
                Root.OnRewardedDone(granted);
                if (granted)
                    _shown += extra;
                Refresh();
            });
        }

        /// <summary>«Дальше» — логическая пауза: здесь может быть interstitial, затем главный экран.</summary>
        private void Next() => Root.Ads.ShowInterstitial(Root.Context.Level.Setup.Level, Root.Context.Level.ShowMenu);

        private void Refresh()
        {
            var loc = Root.Localization;
            _title.text = loc.Get(LocKeys.WonTitle);
            _reward.text = "+" + _shown;
            _doubleLabel.text = loc.Format(LocKeys.WonDouble, Root.Offers.DoubleCoins.Multiplier);
            _double.gameObject.SetActive(Root.Offers.DoubleCoins.IsAvailable || Root.Context.Level.RewardDoubled);
            _double.interactable = Root.Offers.DoubleCoins.IsAvailable && !Root.Ads.IsShowing;
            _nextLabel.text = loc.Get(LocKeys.WonNext);
        }
    }
}
