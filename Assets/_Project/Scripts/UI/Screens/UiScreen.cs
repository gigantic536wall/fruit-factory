using FruitFactory.Gameplay.Data;
using FruitFactory.UI.Widgets;
using UnityEngine;
using UnityEngine.UI;

namespace FruitFactory.UI.Screens
{
    /// <summary>
    /// Экран или попап: собирает себя кодом в Build, показывается и прячется через UIRoot. Логики игры не содержит —
    /// читает сервисы и вызывает их методы.
    /// </summary>
    public abstract class UiScreen
    {
        protected UIRoot Root { get; private set; }

        public RectTransform Rect { get; private set; }

        /// <summary>Подложка экрана (затемнение или фон); null, если Dim выключен.</summary>
        protected Image DimImage { get; private set; }

        public bool IsOpen => Rect != null && Rect.gameObject.activeSelf;

        /// <summary>Затемнять поле под экраном.</summary>
        public virtual bool Dim => true;

        /// <summary>Цвет затемнения; непрозрачный — экран закрывает поле целиком.</summary>
        protected virtual Color DimColor => new Color(0f, 0f, 0f, 0.55f);

        public void Create(UIRoot root, RectTransform parent, string name)
        {
            Root = root;
            Rect = Ui.Stretch(Ui.Rect(parent, name));
            if (Dim)
            {
                DimImage = Ui.Image(Rect, "Dim", null, DimColor, true);
                Ui.Stretch(DimImage.rectTransform);
            }
            Build();
            Rect.gameObject.SetActive(false);
        }

        public void SetVisible(bool visible)
        {
            var wasOpen = IsOpen;
            if (visible)
                Rect.SetAsLastSibling();
            Rect.gameObject.SetActive(visible);
            if (visible)
                OnShow();
            else if (wasOpen)
                OnClosed();
        }

        protected abstract void Build();

        /// <summary>Обновить содержимое перед показом (числа, язык).</summary>
        protected virtual void OnShow()
        {
        }

        /// <summary>Экран закрыт (крестиком, кнопкой или сменой состояния).</summary>
        protected virtual void OnClosed()
        {
        }

        /// <summary>Спрайт цеха для его уровня (0 — закрыт); null, если арта нет.</summary>
        protected static Sprite StationSprite(StationData station, int level)
        {
            var sprites = station.sprites;
            return sprites != null && level >= 0 && level < sprites.Length ? sprites[level] : null;
        }

        /// <summary>
        /// Окно как на макетах: деревянная рамка, лента с заголовком сверху, крестик и (по желанию) монеты справа,
        /// кремовая середина. Возвращает область содержимого; заголовок — в title.
        /// </summary>
        protected RectTransform Window(float width, float height, out TMPro.TextMeshProUGUI title, bool coins = true,
            bool close = true)
        {
            var theme = Root.Theme;
            if (theme.LeavesTitle != null)
            {
                // Листья за рамкой у верхних углов: видны только края, выглядывающие за окно сверху и с боков.
                var leaves = Ui.Image(Rect, "Leaves", theme.LeavesTitle, Color.white);
                leaves.preserveAspect = true;
                var rect = theme.LeavesTitle.rect;
                var leavesWidth = width + 120f;
                Ui.Place(leaves.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(leavesWidth, leavesWidth * rect.height / rect.width),
                    new Vector2(0f, height * 0.5f - 40f));
            }

            var frame = Ui.Image(Rect, "Window", theme.Panel, Color.white, true);
            Ui.Place(frame.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(width, height));
            var inner = Ui.Image(frame.transform, "Inner", theme.Card, Color.white);
            Ui.Stretch(inner.rectTransform, 22f, 24f, 22f, WindowHeader);

            // Лента заголовка слева, монеты и крестик справа — как в «Коллекции» на макете.
            var ribbonWidth = Mathf.Min(width * 0.5f, 620f);
            var ribbon = Ui.Image(frame.transform, "Ribbon", theme.Ribbon, Color.white);
            Ui.Place(ribbon.rectTransform, new Vector2(0f, 1f), new Vector2(ribbonWidth, 124f),
                new Vector2(ribbonWidth * 0.5f + 30f, -WindowHeader * 0.5f));
            title = Ui.Bold(Ui.Text(ribbon.transform, "Title", theme.Font, 64f, theme.LightText), theme);
            Ui.Stretch(title.rectTransform, 24f, 10f, 24f, 6f);
            title.enableAutoSizing = true;
            title.fontSizeMin = 36f;
            title.fontSizeMax = 64f;

            if (close)
            {
                var button = Ui.IconButton(frame.transform, "Close", theme.ButtonBrown, theme.IconClose, () => Root.Close(this));
                Ui.Place((RectTransform)button.transform, new Vector2(1f, 1f), new Vector2(108f, 108f),
                    new Vector2(-74f, -WindowHeader * 0.5f));
            }

            if (coins)
                new CoinPill(Root, frame.transform, new Vector2(1f, 1f), new Vector2(240f, 84f),
                    new Vector2(close ? -270f : -150f, -WindowHeader * 0.5f));

            var content = Ui.Stretch(Ui.Rect(inner.transform, "Content"), 28f, 28f, 28f, 28f);
            return content;
        }

        /// <summary>Высота деревянной шапки окна (лента, крестик, монеты).</summary>
        protected const float WindowHeader = 128f;

        /// <summary>Центральная карточка экрана шириной width; высота подстраивается под содержимое (height — до первой раскладки).</summary>
        protected RectTransform Card(float width, float height)
        {
            var card = Ui.Image(Rect, "Card", Root.Theme.Rounded, Root.Theme.CardColor, true);
            Ui.Place(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(width, height));
            card.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return card.rectTransform;
        }
    }
}
