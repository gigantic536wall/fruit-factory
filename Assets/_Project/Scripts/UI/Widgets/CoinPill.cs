using TMPro;
using UnityEngine;

namespace FruitFactory.UI.Widgets
{
    /// <summary>Плашка монет как на макете: тёмная капсула, монета слева, число. Обновляется сама.</summary>
    public sealed class CoinPill
    {
        private readonly TextMeshProUGUI _text;

        public CoinPill(UIRoot root, Transform parent, Vector2 anchor, Vector2 size, Vector2 offset)
        {
            var theme = root.Theme;
            var pill = Ui.Image(parent, "Coins", theme.Pill, Color.white);
            Rect = Ui.Place(pill.rectTransform, anchor, size, offset);
            var coin = Ui.Image(pill.transform, "Coin", theme.IconCoin, Color.white);
            coin.preserveAspect = true;
            Ui.Place(coin.rectTransform, new Vector2(0f, 0.5f), new Vector2(size.y * 1.15f, size.y * 1.15f), new Vector2(size.y * 0.3f, 0f));
            _text = Ui.Bold(Ui.Text(pill.transform, "Value", theme.Font, size.y * 0.52f, theme.LightText), theme);
            Ui.Stretch(_text.rectTransform, size.y * 0.95f, 0f, 16f, 4f);
            root.Context.Economy.CoinsChanged += Set;
            Set(root.Context.Economy.Coins);
        }

        public RectTransform Rect { get; }

        private void Set(int coins) => _text.text = coins.ToString();
    }
}
