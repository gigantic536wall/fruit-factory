using FruitFactory.Gameplay.Cosmetics;
using FruitFactory.Gameplay.Layout;
using UnityEngine;

namespace FruitFactory.Gameplay.View
{
    /// <summary>
    /// Фон за полем: выбранная плитка BackgroundService, растянутая режимом Tiled на всю видимую область камеры.
    /// Перестраивается при смене раскладки (поворот) и выборе другого фона.
    /// </summary>
    public sealed class BackgroundView
    {
        private const string SortingLayer = "Background";

        private readonly SpriteRenderer _renderer;
        private readonly BackgroundService _backgrounds;
        private readonly LayoutRig _layout;

        public BackgroundView(Transform parent, BackgroundService backgrounds, LayoutRig layout)
        {
            _backgrounds = backgrounds;
            _layout = layout;
            var go = new GameObject("Background");
            go.transform.SetParent(parent, false);
            _renderer = go.AddComponent<SpriteRenderer>();
            _renderer.drawMode = SpriteDrawMode.Tiled;
            _renderer.sortingLayerName = SortingLayer;
            _renderer.sortingOrder = -100;
            _backgrounds.Changed += Refresh;
            _layout.LayoutChanged += _ => Fit();
            Refresh();
        }

        public void Dispose() => _backgrounds.Changed -= Refresh;

        private void Refresh()
        {
            _renderer.sprite = _backgrounds.Count > 0 ? _backgrounds.Entry(_backgrounds.Selected).tile : null;
            Fit();
        }

        /// <summary>Плитка закрывает весь экран с запасом в клетку: при повороте края не мелькают.</summary>
        private void Fit()
        {
            var layout = _layout.Current;
            if (layout == null || _renderer.sprite == null)
                return;
            var size = layout.ScreenSize / layout.CellSize + new Vector2(2f, 2f);
            var center = layout.CameraPosition;
            _renderer.transform.position = new Vector3(center.x, center.y, 0f);
            _renderer.size = size;
        }
    }
}
