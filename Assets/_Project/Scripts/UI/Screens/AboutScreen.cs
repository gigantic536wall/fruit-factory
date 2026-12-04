using FruitFactory.UI.Localization;
using FruitFactory.UI.Widgets;
using TMPro;
using UnityEngine;

namespace FruitFactory.UI.Screens
{
    /// <summary>«О игре»: версия, как играть одной строкой и благодарности (шрифт Nunito — OFL, PluginYG2 — CC0).</summary>
    public sealed class AboutScreen : UiScreen
    {
        private TextMeshProUGUI _title;
        private TextMeshProUGUI _text;

        protected override void Build()
        {
            var theme = Root.Theme;
            var content = Window(900f, 900f, out _title, coins: false);
            _text = Ui.Text(content, "Text", theme.Font, 38f, theme.DarkText, TextAlignmentOptions.Top);
            Ui.Stretch(_text.rectTransform, 10f, 10f, 10f, 10f);
            Root.Localization.Changed += Refresh;
        }

        protected override void OnShow() => Refresh();

        private void Refresh()
        {
            var loc = Root.Localization;
            _title.text = loc.Get(LocKeys.AboutTitle);
            _text.text = loc.Format(LocKeys.AboutText, Application.version);
        }
    }
}
