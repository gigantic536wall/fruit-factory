using FruitFactory.UI.Widgets;
using TMPro;
using UnityEngine;

namespace FruitFactory.UI.Popups
{
    /// <summary>Короткое сообщение внизу экрана («Новый рецепт: Морс»), исчезает само.</summary>
    public sealed class ToastView
    {
        private const float ShowSeconds = 2.2f;

        private readonly RectTransform _rect;
        private readonly TextMeshProUGUI _text;
        private float _left;

        public ToastView(UIRoot root, RectTransform parent)
        {
            var theme = root.Theme;
            var background = Ui.Image(parent, "Toast", theme.Rounded, new Color(0.15f, 0.1f, 0.06f, 0.9f));
            _rect = Ui.Place(background.rectTransform, new Vector2(0.5f, 0.07f), new Vector2(900f, 140f));
            _text = Ui.Text(_rect, "Text", theme.Font, 48f, theme.LightText);
            Ui.Stretch(_text.rectTransform, 24f, 8f, 24f, 8f);
            _rect.gameObject.SetActive(false);
        }

        public void Show(string message)
        {
            _text.text = message;
            _left = ShowSeconds;
            _rect.SetAsLastSibling();
            _rect.gameObject.SetActive(true);
        }

        public void Tick(float deltaTime)
        {
            if (_left <= 0f)
                return;
            _left -= deltaTime;
            if (_left <= 0f)
                _rect.gameObject.SetActive(false);
        }
    }
}
