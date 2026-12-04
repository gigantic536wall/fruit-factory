namespace FruitFactory.Gameplay.Board
{
    public enum CellKind : byte
    {
        Empty = 0,
        Fruit = 1,
        Box = 2,
    }

    /// <summary>
    /// Содержимое клетки. Для фрукта Level — ступень (1…MaxLevel); для ящика-препятствия — спрятанный
    /// внутри фрукт (0 — ящик пустой).
    /// </summary>
    public readonly struct Cell
    {
        public static readonly Cell Empty = default;

        public readonly CellKind Kind;
        public readonly int Level;

        private Cell(CellKind kind, int level)
        {
            Kind = kind;
            Level = level;
        }

        public bool IsEmpty => Kind == CellKind.Empty;

        public bool IsFruit => Kind == CellKind.Fruit;

        public bool IsBox => Kind == CellKind.Box;

        public static Cell Fruit(int level) => new Cell(CellKind.Fruit, level);

        public static Cell Box(int hiddenLevel = 0) => new Cell(CellKind.Box, hiddenLevel);

        public override string ToString() => Kind == CellKind.Empty ? "." : Kind == CellKind.Fruit ? Level.ToString() : "B" + Level;
    }
}
