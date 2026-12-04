using FruitFactory.Gameplay.Layout;
using UnityEngine;

namespace FruitFactory.Gameplay.Data
{
    /// <summary>Размер поля и раскладка экрана. Ящик и порядок поиска свободной клетки добавятся в Ф3.</summary>
    [CreateAssetMenu(menuName = "FruitFactory/Board Config", fileName = "BoardConfig")]
    public sealed class BoardConfig : ScriptableObject
    {
        [SerializeField] private LayoutSpec _layout = new LayoutSpec();

        public LayoutSpec Layout => _layout;

        public int Columns => _layout.columns;

        public int Rows => _layout.rows;

        public int CellCount => _layout.columns * _layout.rows;
    }
}
