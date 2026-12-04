using UnityEngine;

namespace FruitFactory.Gameplay.Data
{
    /// <summary>Один вид фрукта. Новый фрукт — новый ассет, а не префаб: FruitView берёт отсюда спрайт и масштаб.</summary>
    [CreateAssetMenu(menuName = "FruitFactory/Fruit", fileName = "Fruit_")]
    public sealed class FruitData : ScriptableObject
    {
        [Tooltip("Неизменный после релиза id: на него ссылаются сохранения.")]
        public string id;
        [Tooltip("Ступень в цепочке: 1 — вишня … 10 — арбуз.")]
        [Range(1, 10)] public int level = 1;
        public string nameKey;
        public Sprite sprite;
        public Sprite silhouette;
        [Tooltip("Размер на клетке, доля клетки.")]
        [Range(0.3f, 1f)] public float scale = 0.55f;
        [Tooltip("Цена в заказе, монет; 0 — в заказах не встречается.")]
        [Min(0)] public int orderValue;
        [Tooltip("Цвет-заглушка для greybox и частиц сока.")]
        public Color tint = Color.white;
    }
}
