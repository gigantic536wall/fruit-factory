using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FruitFactory.UI.Widgets
{
    /// <summary>
    /// Построитель uGUI из кода: канвасы, панели, тексты, кнопки. Экраны собирают себя через него,
    /// поэтому интерфейс не зависит от ручной вёрстки префабов. Размеры — в пикселях опорного разрешения 1080 × 1920.
    /// </summary>
    public static class Ui
    {
        public static readonly Vector2 ReferenceResolution = new Vector2(1080f, 1920f);

        public static Canvas Canvas(Transform parent, string name, int sortOrder)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.matchWidthOrHeight = 0f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static RectTransform Rect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        /// <summary>Растянуть на весь родитель с отступами (left, bottom, right, top).</summary>
        public static RectTransform Stretch(RectTransform rt, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        /// <summary>Фиксированный размер в точке привязки (0…1 по осям родителя).</summary>
        public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 size, Vector2 offset = default)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = offset;
            return rt;
        }

        public static Image Image(Transform parent, string name, Sprite sprite, Color color, bool raycast = false)
        {
            var rt = Rect(parent, name);
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = raycast;
            if (sprite != null && sprite.border != Vector4.zero)
                image.type = UnityEngine.UI.Image.Type.Sliced;
            return image;
        }

        public static TextMeshProUGUI Text(Transform parent, string name, TMP_FontAsset font, float size, Color color,
            TextAlignmentOptions alignment = TextAlignmentOptions.Center)
        {
            var rt = Rect(parent, name);
            var text = rt.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.Normal;
            return text;
        }

        /// <summary>Кнопка: фон + подпись. Подпись возвращается, чтобы экран мог её менять (цена, язык).</summary>
        public static Button Button(Transform parent, string name, Sprite background, Color color, TMP_FontAsset font,
            float fontSize, Color textColor, Action onClick, out TextMeshProUGUI label)
        {
            var image = Image(parent, name, background, color, true);
            var button = image.gameObject.AddComponent<Button>();
            var colors = button.colors;
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f);
            colors.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.7f);
            button.colors = colors;
            if (onClick != null)
                button.onClick.AddListener(() => onClick());
            label = Text(image.transform, "Label", font, fontSize, textColor);
            Stretch(label.rectTransform, 16f, 8f, 16f, 8f);
            return button;
        }

        /// <summary>Надпись в стиле макетов: жирный шрифт темы, белая (или цветная) с тёмной обводкой — общий материал темы.</summary>
        public static TextMeshProUGUI Bold(TextMeshProUGUI text, UiTheme theme)
        {
            if (theme.FontBold != null)
                text.font = theme.FontBold;
            text.fontSharedMaterial = theme.Outlined;
            return text;
        }

        /// <summary>
        /// Объёмная кнопка из кита: фон-спрайт уже окрашен, надпись белая с обводкой, иконка слева (если есть).
        /// </summary>
        public static Button KitButton(Transform parent, string name, Sprite background, UiTheme theme, float fontSize,
            Action onClick, out TextMeshProUGUI label, Sprite icon = null, float iconSize = 0f)
        {
            var button = Button(parent, name, background, Color.white, theme.Font, fontSize, theme.LightText, onClick, out label);
            Bold(label, theme);
            var colors = button.colors;
            colors.disabledColor = new Color(0.75f, 0.75f, 0.75f, 0.8f);
            button.colors = colors;
            if (icon != null)
            {
                var size = iconSize > 0f ? iconSize : fontSize * 1.5f;
                var image = Image(button.transform, "Icon", icon, Color.white);
                image.preserveAspect = true;
                Place(image.rectTransform, new Vector2(0f, 0.5f), new Vector2(size, size), new Vector2(size * 0.5f + 26f, 4f));
                label.rectTransform.offsetMin = new Vector2(size + 30f, label.rectTransform.offsetMin.y);
            }

            label.rectTransform.offsetMin += new Vector2(0f, 8f);
            return button;
        }

        /// <summary>Квадратная кнопка-иконка (пауза, крестик).</summary>
        public static Button IconButton(Transform parent, string name, Sprite background, Sprite icon, Action onClick,
            float iconFill = 0.55f)
        {
            var image = Image(parent, name, background, Color.white, true);
            var button = image.gameObject.AddComponent<Button>();
            if (onClick != null)
                button.onClick.AddListener(() => onClick());
            var glyph = Image(image.transform, "Icon", icon, Color.white);
            glyph.preserveAspect = true;
            glyph.rectTransform.anchorMin = new Vector2(0.5f - iconFill * 0.5f, 0.5f - iconFill * 0.5f + 0.03f);
            glyph.rectTransform.anchorMax = new Vector2(0.5f + iconFill * 0.5f, 0.5f + iconFill * 0.5f + 0.03f);
            glyph.rectTransform.offsetMin = Vector2.zero;
            glyph.rectTransform.offsetMax = Vector2.zero;
            return button;
        }

        /// <summary>Ряд: дети по горизонтали, по центру.</summary>
        public static HorizontalLayoutGroup Row(RectTransform rt, float spacing, bool expand)
        {
            var layout = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = expand;
            layout.childControlHeight = expand;
            layout.childForceExpandWidth = expand;
            layout.childForceExpandHeight = expand;
            return layout;
        }

        /// <summary>Ширина элемента внутри Row.</summary>
        public static T Width<T>(T component, float width) where T : Component
        {
            var element = component.gameObject.GetComponent<LayoutElement>();
            if (element == null)
                element = component.gameObject.AddComponent<LayoutElement>();
            element.preferredWidth = width;
            element.minWidth = width;
            return component;
        }

        public static VerticalLayoutGroup Column(RectTransform rt, float spacing, int padding = 0)
        {
            var layout = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.padding = new RectOffset(padding, padding, padding, padding);
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return layout;
        }

        /// <summary>Высота элемента внутри Column.</summary>
        public static T Height<T>(T component, float height) where T : Component
        {
            var element = component.gameObject.GetComponent<LayoutElement>();
            if (element == null)
                element = component.gameObject.AddComponent<LayoutElement>();
            element.preferredHeight = height;
            element.minHeight = height;
            return component;
        }
    }
}
