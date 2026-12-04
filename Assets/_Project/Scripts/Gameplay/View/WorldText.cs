using TMPro;
using UnityEngine;

namespace FruitFactory.Gameplay.View
{
    /// <summary>
    /// Текст в мире (на ящике, на карточках заказов) — TextMeshPro со шрифтом игры (Nunito ExtraBold SDF, кириллица и латиница).
    /// height — высота строки в мировых единицах (клетках).
    /// </summary>
    public static class WorldText
    {
        // Для TextMeshPro в мире 1 пункт кегля ≈ 0,1 единицы высоты строки.
        private const float PointsPerUnit = 10f;

        public static TextMeshPro Create(Transform parent, string name, float height, Color color, string sortingLayer,
            TMP_FontAsset font, int sortingOrder = 0)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<TextMeshPro>();
            if (font != null)
                text.font = font;
            text.fontSize = height * PointsPerUnit;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.rectTransform.sizeDelta = new Vector2(4f, 1f);
            var renderer = text.GetComponent<MeshRenderer>();
            renderer.sortingLayerName = sortingLayer;
            renderer.sortingOrder = sortingOrder;
            return text;
        }
    }
}
