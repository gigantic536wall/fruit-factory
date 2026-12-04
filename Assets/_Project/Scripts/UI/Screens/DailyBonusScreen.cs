using FruitFactory.UI.Localization;
using FruitFactory.UI.Widgets;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FruitFactory.UI.Screens
{
    /// <summary>
    /// Ежедневный бонус: 7 карточек дней (пройденные — с галочкой, сегодняшняя — подсвечена), «Забрать»
    /// и «×2 за рекламу» (DailyDoubleOffer через AdService). Уже забран — «Следующий бонус завтра».
    /// </summary>
    public sealed class DailyBonusScreen : UiScreen
    {
        private const float DayWidth = 208f;
        private const float DayHeight = 230f;

        private TextMeshProUGUI _title;
        private TextMeshProUGUI _claimLabel;
        private TextMeshProUGUI _doubleLabel;
        private TextMeshProUGUI _tomorrow;
        private Image[] _days;
        private TextMeshProUGUI[] _dayLabels;
        private TextMeshProUGUI[] _dayRewards;
        private Image[] _dayChecks;
        private Button _claim;
        private Button _double;

        protected override void Build()
        {
            var theme = Root.Theme;
            var daily = Root.Daily;
            var content = Window(1040f, 1080f, out _title);
            Ui.Column(content, 20f);

            var grid = Ui.Height(Ui.Rect(content, "Days"), DayHeight * 2 + 20f);
            var layout = grid.gameObject.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(DayWidth, DayHeight);
            layout.spacing = new Vector2(18f, 20f);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 4;

            var count = daily.Days;
            _days = new Image[count];
            _dayLabels = new TextMeshProUGUI[count];
            _dayRewards = new TextMeshProUGUI[count];
            _dayChecks = new Image[count];
            for (var i = 0; i < count; i++)
            {
                _days[i] = Ui.Image(grid, "Day" + (i + 1), theme.Card, Color.white);
                _dayLabels[i] = Ui.Text(_days[i].transform, "Label", theme.Font, 32f, theme.MutedText);
                Ui.Place(_dayLabels[i].rectTransform, new Vector2(0.5f, 1f), new Vector2(DayWidth, 50f), new Vector2(0f, -36f));
                var coin = Ui.Image(_days[i].transform, "Coin", theme.IconCoin, Color.white);
                coin.preserveAspect = true;
                Ui.Place(coin.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(90f, 90f), new Vector2(0f, 4f));
                _dayRewards[i] = Ui.Text(_days[i].transform, "Reward", theme.Heavy, 38f, theme.DarkText);
                Ui.Place(_dayRewards[i].rectTransform, new Vector2(0.5f, 0f), new Vector2(DayWidth, 50f), new Vector2(0f, 36f));
                _dayChecks[i] = Ui.Image(_days[i].transform, "Check", theme.Check, Color.white);
                Ui.Place(_dayChecks[i].rectTransform, new Vector2(1f, 1f), new Vector2(64f, 64f), new Vector2(-12f, -12f));
            }

            _tomorrow = Ui.Height(Ui.Text(content, "Tomorrow", theme.Font, 40f, theme.MutedText), 60f);
            _claim = Ui.Height(Ui.KitButton(content, "Claim", theme.ButtonGreen, theme, 58f, Claim, out _claimLabel,
                theme.IconCoin, 84f), 150f);
            _double = Ui.Height(Ui.KitButton(content, "Double", theme.ButtonOrange, theme, 48f, Double, out _doubleLabel,
                theme.IconAd, 76f), 130f);
            Root.Localization.Changed += Refresh;
        }

        protected override void OnShow() => Refresh();

        private void Claim()
        {
            var coins = Root.Daily.Claim();
            if (coins > 0)
                Root.Toast.Show("+" + coins);
            Refresh();
        }

        private void Double()
        {
            Root.Ads.TryShowRewarded(Root.DailyOffer, granted =>
            {
                Root.OnRewardedDone(granted);
                if (IsOpen)
                    Refresh();
            });
        }

        private void Refresh()
        {
            var loc = Root.Localization;
            var daily = Root.Daily;
            var can = daily.CanClaim;
            var today = daily.DayIndex;
            _title.text = loc.Get(LocKeys.DailyTitle);
            for (var i = 0; i < _days.Length; i++)
            {
                _dayLabels[i].text = loc.Format(LocKeys.DailyDay, i + 1);
                _dayRewards[i].text = daily.Reward(i).ToString();
                var taken = can ? i < today : i <= today;
                _dayChecks[i].gameObject.SetActive(taken);
                _days[i].color = i == today && can ? new Color(0.8f, 1f, 0.72f) : taken ? new Color(0.9f, 0.9f, 0.88f) : Color.white;
            }

            _tomorrow.gameObject.SetActive(!can);
            _tomorrow.text = loc.Get(LocKeys.DailyTomorrow);
            _claim.gameObject.SetActive(can);
            _double.gameObject.SetActive(can);
            _claimLabel.text = loc.Format(LocKeys.DailyClaim, daily.TodayReward);
            _doubleLabel.text = loc.Format(LocKeys.DailyDouble, daily.TodayReward * 2);
            _double.interactable = !Root.Ads.IsShowing;
        }
    }
}
