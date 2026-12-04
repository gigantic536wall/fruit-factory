using System;
using TMPro;
using UnityEngine;

namespace FruitFactory.UI
{
    /// <summary>
    /// Спрайты, цвета и шрифт интерфейса (дизайн по макетам владельца: дерево, кремовые карточки, объёмные кнопки).
    /// Кит и иконки — процедурные (Tools/gen_sprites.py kit); иллюстрации из Docs/ART_REQUEST.md, когда появятся,
    /// подменяют их через Tools → Apply Art. Пустое поле иллюстрации — экран рисует свою заглушку.
    /// </summary>
    [Serializable]
    public sealed class UiTheme
    {
        [Tooltip("Основной шрифт: надписи, подсказки, подписи (Nunito SemiBold).")]
        public TMP_FontAsset Font;
        [Tooltip("Жирный шрифт кнопок и заголовков с обводкой (Nunito ExtraBold); без него — Font.")]
        public TMP_FontAsset FontBold;

        /// <summary>Жирный шрифт без обводки — названия на карточках и строках; без FontBold — основной.</summary>
        public TMP_FontAsset Heavy => FontBold != null ? FontBold : Font;
        [Tooltip("Скруглённый прямоугольник с 9-slice.")]
        public Sprite Rounded;
        public Sprite Circle;
        public Sprite Check;
        [Tooltip("Рука подсказки; pivot — кончик пальца.")]
        public Sprite Hand;

        [Header("Кит (9-slice)")]
        public Sprite Panel;
        public Sprite Card;
        public Sprite Pill;
        public Sprite Ribbon;
        public Sprite ButtonGreen;
        public Sprite ButtonBrown;
        public Sprite ButtonOrange;
        public Sprite ButtonGray;
        public Sprite ToggleOn;
        public Sprite ToggleOff;

        [Header("Иконки")]
        public Sprite IconCoin;
        public Sprite IconStar;
        public Sprite IconSettings;
        public Sprite IconMusic;
        public Sprite IconSound;
        public Sprite IconVibration;
        public Sprite IconLanguage;
        public Sprite IconGift;
        public Sprite IconCollection;
        public Sprite IconBackgrounds;
        public Sprite IconAd;
        public Sprite IconPlay;
        public Sprite IconPause;
        public Sprite IconClose;
        public Sprite IconBack;
        public Sprite IconInfo;
        public Sprite IconLock;
        public Sprite IconUp;

        [Header("Иллюстрации (необязательно)")]
        public Sprite LogoRu;
        public Sprite LogoEn;
        public Sprite MenuBackgroundLandscape;
        public Sprite MenuBackgroundPortrait;
        public Sprite LeavesCorner;
        public Sprite LeavesTitle;
        [Tooltip("Большая кнопка «Продолжить» с листьями по краям (btn_play.png); без неё — ButtonGreen.")]
        public Sprite ButtonPlay;

        [Header("Цвета")]
        public Color CardColor = new Color(0.98f, 0.93f, 0.82f);
        public Color PrimaryColor = new Color(0.36f, 0.72f, 0.28f);
        public Color SecondaryColor = new Color(0.95f, 0.62f, 0.18f);
        public Color NeutralColor = new Color(0.55f, 0.42f, 0.32f);
        public Color DarkText = new Color(0.36f, 0.22f, 0.12f);
        public Color MutedText = new Color(0.55f, 0.43f, 0.33f);
        public Color LightText = Color.white;
        public Color CoinColor = new Color(1f, 0.8f, 0.2f);
        public Color Outline = new Color(0.24f, 0.13f, 0.07f);
        public Color TitleColor = new Color(1f, 0.86f, 0.35f);

        [NonSerialized] private Material _outlined;

        /// <summary>Общий материал шрифта с тёмной обводкой: все такие надписи рисуются одним батчем.</summary>
        public Material Outlined
        {
            get
            {
                var font = FontBold != null ? FontBold : Font;
                if (_outlined != null || font == null)
                    return _outlined;
                _outlined = new Material(font.material) { name = font.name + " Outlined" };
                _outlined.EnableKeyword(ShaderUtilities.Keyword_Outline);
                _outlined.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.22f);
                _outlined.SetColor(ShaderUtilities.ID_OutlineColor, Outline);
                _outlined.SetFloat(ShaderUtilities.ID_FaceDilate, 0.12f);
                return _outlined;
            }
        }
    }
}
