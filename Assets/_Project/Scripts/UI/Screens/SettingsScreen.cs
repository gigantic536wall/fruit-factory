using FruitFactory.Core;
using FruitFactory.Gameplay.Level;
using FruitFactory.UI.Localization;
using FruitFactory.UI.Widgets;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FruitFactory.UI.Screens
{
    /// <summary>
    /// Настройки по макету — это «меню»: на время показа уровень на паузе (PauseReason.Menu). Музыка, звуки,
    /// вибрация (в прогрессе), язык, ежедневный бонус, вход в аккаунт Яндекса (только по кнопке, пункт 1.2.1),
    /// «О игре», выход в главное меню во время уровня.
    /// </summary>
    public sealed class SettingsScreen : UiScreen
    {
        private const float RowHeight = 112f;

        private TextMeshProUGUI _title;
        private TextMeshProUGUI _musicLabel;
        private TextMeshProUGUI _soundLabel;
        private TextMeshProUGUI _vibrationLabel;
        private TextMeshProUGUI _languageLabel;
        private TextMeshProUGUI _languageValue;
        private TextMeshProUGUI _dailyTitle;
        private TextMeshProUGUI _dailyHint;
        private TextMeshProUGUI _loginLabel;
        private TextMeshProUGUI _aboutLabel;
        private TextMeshProUGUI _toMenuLabel;
        private UiToggle _music;
        private UiToggle _sound;
        private UiToggle _vibration;
        private GameObject _login;
        private GameObject _toMenu;

        protected override void Build()
        {
            var theme = Root.Theme;
            var content = Window(1040f, 1400f, out _title);
            Ui.Column(content, 16f);

            var settings = Ui.Height(Ui.Image(content, "Settings", theme.Card, Color.white).rectTransform, RowHeight * 4 + 40f);
            var list = Ui.Stretch(Ui.Rect(settings, "List"), 30f, 20f, 30f, 20f);
            Ui.Column(list, 0f);
            _music = ToggleRow(list, theme.IconMusic, out _musicLabel, on =>
            {
                Root.Context.Progress.musicOn = on;
                ApplyAudio();
            });
            _sound = ToggleRow(list, theme.IconSound, out _soundLabel, on =>
            {
                Root.Context.Progress.soundOn = on;
                ApplyAudio();
            });
            _vibration = ToggleRow(list, theme.IconVibration, out _vibrationLabel,
                on => Root.Context.Progress.vibrationOn = on);
            var language = Row(list, theme.IconLanguage, out _languageLabel);
            var pick = Ui.KitButton(language, "Pick", theme.ButtonBrown, theme, 36f, ToggleLanguage, out _languageValue);
            Ui.Place((RectTransform)pick.transform, new Vector2(1f, 0.5f), new Vector2(280f, 92f), new Vector2(-140f, 0f));

            // Ежедневный бонус — карточка-кнопка с подарком и подсказкой.
            var daily = Ui.Height(Ui.Image(content, "Daily", theme.Card, Color.white, true).rectTransform, 140f);
            daily.gameObject.AddComponent<Button>().onClick.AddListener(() => Root.Open(Root.DailyBonus));
            var gift = Ui.Image(daily, "Icon", theme.IconGift, Color.white);
            gift.preserveAspect = true;
            Ui.Place(gift.rectTransform, new Vector2(0f, 0.5f), new Vector2(96f, 96f), new Vector2(84f, 0f));
            _dailyTitle = Ui.Text(daily, "Title", theme.Heavy, 40f, theme.DarkText, TextAlignmentOptions.BottomLeft);
            Ui.Stretch(_dailyTitle.rectTransform, 160f, 64f, 60f, 18f);
            _dailyHint = Ui.Text(daily, "Hint", theme.Font, 28f, theme.MutedText, TextAlignmentOptions.TopLeft);
            Ui.Stretch(_dailyHint.rectTransform, 160f, 16f, 60f, 80f);
            var chevron = Ui.Text(daily, "Chevron", theme.Font, 56f, theme.MutedText);
            chevron.text = ">";
            Ui.Place(chevron.rectTransform, new Vector2(1f, 0.5f), new Vector2(60f, 100f), new Vector2(-44f, 4f));

            _login = Ui.Height(Ui.KitButton(content, "Login", theme.ButtonOrange, theme, 42f, Login, out _loginLabel,
                theme.IconStar, 70f), 120f).gameObject;
            Ui.Height(Ui.KitButton(content, "About", theme.ButtonBrown, theme, 42f, () => Root.Open(Root.About),
                out _aboutLabel, theme.IconInfo, 70f), 120f);
            _toMenu = Ui.Height(Ui.KitButton(content, "ToMenu", theme.ButtonBrown, theme, 44f, ToMenu, out _toMenuLabel,
                theme.IconBack, 64f), 130f).gameObject;
            Root.Localization.Changed += Refresh;
        }

        private RectTransform Row(RectTransform list, Sprite icon, out TextMeshProUGUI label)
        {
            var theme = Root.Theme;
            var row = Ui.Height(Ui.Rect(list, "Row"), RowHeight);
            var image = Ui.Image(row, "Icon", icon, Color.white);
            image.preserveAspect = true;
            Ui.Place(image.rectTransform, new Vector2(0f, 0.5f), new Vector2(76f, 76f), new Vector2(46f, 0f));
            label = Ui.Text(row, "Label", theme.Heavy, 42f, theme.DarkText, TextAlignmentOptions.Left);
            Ui.Stretch(label.rectTransform, 112f, 0f, 320f, 0f);
            return row;
        }

        private UiToggle ToggleRow(RectTransform list, Sprite icon, out TextMeshProUGUI label, System.Action<bool> changed)
        {
            var row = Row(list, icon, out label);
            var toggle = new UiToggle(row, "Toggle", Root.Theme, changed);
            Ui.Place(toggle.Rect, new Vector2(1f, 0.5f), new Vector2(170f, 88f), new Vector2(-95f, 0f));
            return toggle;
        }

        protected override void OnShow()
        {
            Root.Context.Pause.Pause(PauseReason.Menu);
            var progress = Root.Context.Progress;
            _music.Value = progress.musicOn;
            _sound.Value = progress.soundOn;
            _vibration.Value = progress.vibrationOn;
            _toMenu.SetActive(Root.Context.Level.State == LevelState.Playing);
            _login.SetActive(!Root.Platform.IsAuthorized);
            Refresh();
        }

        protected override void OnClosed() => Root.Context.Pause.Resume(PauseReason.Menu);

        private void ToMenu()
        {
            Root.Close(this);
            Root.Context.Level.ShowMenu();
        }

        private void ApplyAudio()
        {
            var progress = Root.Context.Progress;
            Root.Audio.ApplySettings(progress.musicOn, progress.soundOn);
        }

        private void ToggleLanguage()
        {
            var loc = Root.Localization;
            loc.SetLanguage(loc.Current == Language.Ru ? Language.En : Language.Ru);
        }

        private void Login() => Root.Platform.RequestAuth(_ => _login.SetActive(!Root.Platform.IsAuthorized));

        private void Refresh()
        {
            var loc = Root.Localization;
            _title.text = loc.Get(LocKeys.SettingsTitle);
            _musicLabel.text = loc.Get(LocKeys.SettingsMusic);
            _soundLabel.text = loc.Get(LocKeys.SettingsSfx);
            _vibrationLabel.text = loc.Get(LocKeys.SettingsVibration);
            _languageLabel.text = loc.Get(LocKeys.SettingsLanguageLabel);
            _languageValue.text = loc.Get(LocKeys.SettingsLanguageName);
            _dailyTitle.text = loc.Get(LocKeys.SettingsDaily);
            _dailyHint.text = loc.Get(LocKeys.SettingsDailyHint);
            _loginLabel.text = loc.Get(LocKeys.SettingsLogin);
            _aboutLabel.text = loc.Get(LocKeys.SettingsAbout);
            _toMenuLabel.text = loc.Get(LocKeys.SettingsToMenu);
        }
    }
}
