using FruitFactory.Core.Interfaces;
using TMPro;
using UnityEngine;

namespace FruitFactory.Gameplay.View
{
    /// <summary>
    /// Всплывающий текст в мире («+40» над закрытым заказом, «+1 ход»): выпрыгивает, поднимается и тает.
    /// Пул фиксированного размера; если все заняты — переиспользуется самый старый.
    /// </summary>
    public sealed class FloatingText : ITickable
    {
        private const string SortingLayer = "FX";
        private const float LifeSec = 0.9f;
        private const float Rise = 0.9f;
        private const float PopSec = 0.12f;
        private const float PopScale = 1.3f;
        private const float FadeShare = 0.45f;

        private readonly Item[] _items;

        private struct Item
        {
            public TextMeshPro Text;
            public Vector3 Start;
            public Color Color;
            public float Age;
            public bool Alive;
        }

        public FloatingText(Transform parent, TMP_FontAsset font, float height, int capacity)
        {
            var root = new GameObject("FloatingText").transform;
            root.SetParent(parent, false);
            _items = new Item[capacity];
            for (var i = 0; i < capacity; i++)
            {
                var text = WorldText.Create(root, "Text", height, Color.white, SortingLayer, font, 60);
                text.outlineWidth = 0.2f;
                text.outlineColor = new Color32(60, 35, 20, 255);
                text.enabled = false;
                _items[i] = new Item { Text = text };
            }
        }

        public void Show(Vector2 position, string text, Color color)
        {
            var index = 0;
            for (var i = 0; i < _items.Length; i++)
            {
                if (!_items[i].Alive)
                {
                    index = i;
                    break;
                }

                if (_items[i].Age > _items[index].Age)
                    index = i;
            }

            ref var item = ref _items[index];
            item.Start = new Vector3(position.x, position.y, 0f);
            item.Color = color;
            item.Age = 0f;
            item.Alive = true;
            item.Text.text = text;
            item.Text.color = color;
            item.Text.transform.localPosition = item.Start;
            item.Text.transform.localScale = Vector3.zero;
            item.Text.enabled = true;
        }

        public void Tick(float deltaTime)
        {
            for (var i = 0; i < _items.Length; i++)
            {
                ref var item = ref _items[i];
                if (!item.Alive)
                    continue;
                item.Age += deltaTime;
                var k = item.Age / LifeSec;
                if (k >= 1f)
                {
                    item.Alive = false;
                    item.Text.enabled = false;
                    continue;
                }

                var scale = item.Age < PopSec
                    ? Mathf.Lerp(0f, PopScale, item.Age / PopSec)
                    : Mathf.Lerp(PopScale, 1f, Mathf.Clamp01((item.Age - PopSec) / PopSec));
                item.Text.transform.localScale = Vector3.one * scale;
                item.Text.transform.localPosition = item.Start + Vector3.up * (Rise * (1f - (1f - k) * (1f - k)));
                var color = item.Color;
                color.a = k < 1f - FadeShare ? 1f : (1f - k) / FadeShare;
                item.Text.color = color;
            }
        }
    }
}
