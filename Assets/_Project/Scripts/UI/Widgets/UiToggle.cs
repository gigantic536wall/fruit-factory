using System;
using UnityEngine;
using UnityEngine.UI;

namespace FruitFactory.UI.Widgets
{
    /// <summary>Переключатель как на макете: зелёный — включено, серый — выключено. Нажатие меняет значение.</summary>
    public sealed class UiToggle
    {
        private readonly Image _image;
        private readonly Sprite _on;
        private readonly Sprite _off;
        private bool _value;

        public UiToggle(Transform parent, string name, UiTheme theme, Action<bool> onChanged)
        {
            _on = theme.ToggleOn;
            _off = theme.ToggleOff;
            _image = Ui.Image(parent, name, _off, Color.white, true);
            _image.preserveAspect = true;
            var button = _image.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() =>
            {
                Value = !_value;
                onChanged?.Invoke(_value);
            });
        }

        public RectTransform Rect => _image.rectTransform;

        public bool Value
        {
            get => _value;
            set
            {
                _value = value;
                _image.sprite = value ? _on : _off;
            }
        }
    }
}
