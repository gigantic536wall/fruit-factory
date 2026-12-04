using FruitFactory.Gameplay.Data;
using FruitFactory.Gameplay.Orders;
using FruitFactory.Gameplay.View;
using TMPro;
using UnityEngine;

namespace FruitFactory.UI.Orders
{
    /// <summary>
    /// Карточка заказа: кремовая карточка (9-slice) с одним или двумя фруктами, галочками сданных частей и наградой.
    /// Подсвечивается, когда в руке фрукт, который ей нужен.
    /// </summary>
    public sealed class OrderCardView : MonoBehaviour
    {
        private static readonly Color CardColor = Color.white;
        private static readonly Color HighlightColor = new Color(1f, 0.92f, 0.5f);
        private static readonly Color DoneTint = new Color(1f, 1f, 1f, 0.35f);
        private const float IconSize = 0.45f;
        private const float IconSpacing = 0.26f;
        private const float IconRaise = 0.1f;
        private const float CheckScale = 0.45f;
        private const float CheckOffset = 0.14f;
        private const float RewardDrop = -0.33f;
        private const float RewardHeight = 0.24f;

        private SpriteRenderer _background;
        private SpriteRenderer[] _icons;
        private SpriteRenderer[] _checks;
        private TextMeshPro _reward;
        private ChainData _chain;
        private Vector2 _size;

        public Order Order { get; private set; }

        public void Build(Sprite square, Sprite check, ChainData chain, TMP_FontAsset font)
        {
            _chain = chain;
            _background = NewSprite("Background", square, 0);
            if (square != null && square.border != Vector4.zero)
                _background.drawMode = SpriteDrawMode.Sliced;
            _icons = new[] { NewSprite("IconA", null, 1), NewSprite("IconB", null, 1) };
            _checks = new[] { NewSprite("CheckA", check, 2), NewSprite("CheckB", check, 2) };
            _reward = WorldText.Create(transform, "Reward", RewardHeight, new Color(0.25f, 0.15f, 0.05f), "FX", font, 3);
        }

        /// <summary>Положение и размер карточки в мире (единица = клетка поля).</summary>
        public void Place(Vector2 center, Vector2 size)
        {
            _size = size;
            transform.localPosition = new Vector3(center.x, center.y, 0f);
            transform.localScale = Vector3.one;
            if (_background.drawMode == SpriteDrawMode.Sliced)
                _background.size = size;
            else
                _background.transform.localScale = new Vector3(size.x, size.y, 1f);
            Layout();
        }

        public void Show(Order order)
        {
            Order = order;
            gameObject.SetActive(order != null);
            if (order == null)
                return;

            for (var part = 0; part < 2; part++)
            {
                var visible = part < order.Count;
                _icons[part].enabled = visible;
                _checks[part].enabled = visible && order.IsDone(part);
                if (!visible)
                    continue;
                var fruit = _chain.Get(order.LevelAt(part));
                _icons[part].sprite = fruit != null ? fruit.sprite : null;
                _icons[part].color = order.IsDone(part) ? DoneTint : Color.white;
            }

            _reward.text = order.IsRecipe ? $"+{order.Reward}  x1.5" : $"+{order.Reward}";
            Layout();
        }

        public void SetHighlight(bool on) => _background.color = on ? HighlightColor : CardColor;

        /// <summary>Размеры детей считаются от меньшей стороны карточки u (в клетках).</summary>
        private void Layout()
        {
            if (_size.x <= 0f || _size.y <= 0f)
                return;
            var u = Mathf.Min(_size.x, _size.y);
            var two = Order != null && Order.Count > 1;
            for (var i = 0; i < 2; i++)
            {
                var x = two ? (i == 0 ? -IconSpacing : IconSpacing) * u : 0f;
                _icons[i].transform.localScale = Vector3.one * (IconSize * u);
                _icons[i].transform.localPosition = new Vector3(x, IconRaise * u, 0f);
                _checks[i].transform.localScale = Vector3.one * (IconSize * CheckScale * u);
                _checks[i].transform.localPosition = _icons[i].transform.localPosition + new Vector3(CheckOffset * u, CheckOffset * u, 0f);
            }

            _reward.transform.localScale = Vector3.one * u;
            _reward.transform.localPosition = new Vector3(0f, RewardDrop * u, 0f);
        }

        private SpriteRenderer NewSprite(string name, Sprite sprite, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingLayerName = "FX";
            renderer.sortingOrder = order;
            if (order == 0)
                renderer.color = CardColor;
            return renderer;
        }
    }
}
