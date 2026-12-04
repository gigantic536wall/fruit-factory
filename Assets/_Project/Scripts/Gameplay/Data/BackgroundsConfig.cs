using System;
using UnityEngine;

namespace FruitFactory.Gameplay.Data
{
    /// <summary>Фоны игрового экрана: бесшовная плитка, цена в монетах или число просмотров рекламы.</summary>
    [CreateAssetMenu(menuName = "FruitFactory/Backgrounds Config", fileName = "BackgroundsConfig")]
    public sealed class BackgroundsConfig : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            [Tooltip("Неизменный после релиза id (по нему ключ названия bg.<id>).")]
            public string id;
            public Sprite tile;
            [Tooltip("Цена в монетах; 0 — не продаётся за монеты.")]
            [Min(0)] public int price;
            [Tooltip("Сколько раз посмотреть рекламу; 0 — не открывается рекламой.")]
            [Min(0)] public int adViews;

            public bool IsFree => price == 0 && adViews == 0;
        }

        [Tooltip("Первый фон — бесплатный и выбран по умолчанию.")]
        public Entry[] entries = Array.Empty<Entry>();
    }
}
