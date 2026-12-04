using System;

namespace FruitFactory.Gameplay.Board
{
    /// <summary>
    /// Снимок поля для сохранения (≤ 1 КБ). Кодировка клетки: 0 — пусто, 1…99 — фрукт этой ступени,
    /// 100 + n — ящик-препятствие со спрятанным фруктом n (100 — пустой ящик).
    /// </summary>
    [Serializable]
    public sealed class BoardSnapshot
    {
        public const int BoxBase = 100;

        public int columns;
        public int rows;
        public int[] cells = new int[0];

        public static int Encode(Cell cell)
        {
            switch (cell.Kind)
            {
                case CellKind.Fruit:
                    return cell.Level;
                case CellKind.Box:
                    return BoxBase + cell.Level;
                default:
                    return 0;
            }
        }

        public static bool TryDecode(int code, int maxLevel, out Cell cell)
        {
            cell = Cell.Empty;
            if (code == 0)
                return true;
            if (code >= 1 && code <= maxLevel)
            {
                cell = Cell.Fruit(code);
                return true;
            }

            var hidden = code - BoxBase;
            if (hidden >= 0 && hidden <= maxLevel)
            {
                cell = Cell.Box(hidden);
                return true;
            }

            return false;
        }
    }
}
