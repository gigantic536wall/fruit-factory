using UnityEngine;

namespace FruitFactory.Gameplay.Layout
{
    /// <summary>
    /// Раскладка экрана под ориентацию и безопасную зону. Все прямоугольники — в экранных пикселях
    /// (начало внизу слева, как у Input). Мир устроен просто: клетка = 1 единица, центр поля в (0, 0);
    /// камера подстраивается под раскладку (OrthographicSize, CameraPosition).
    /// Клетки нумеруются от нижнего левого угла: (0, 0) — ближняя к ящику в портрете.
    /// </summary>
    public sealed class BoardLayout
    {
        private BoardLayout(LayoutSpec spec, Vector2 screenSize, Rect safeArea)
        {
            Columns = spec.columns;
            Rows = spec.rows;
            ScreenSize = screenSize;
            SafeArea = safeArea;
            IsPortrait = screenSize.x < screenSize.y;
        }

        public int Columns { get; }
        public int Rows { get; }
        public Vector2 ScreenSize { get; }
        public Rect SafeArea { get; }
        public bool IsPortrait { get; }

        /// <summary>Размер клетки в пикселях экрана.</summary>
        public float CellSize { get; private set; }

        public Rect Board { get; private set; }
        public Rect Crate { get; private set; }
        public Rect Orders { get; private set; }
        public Rect TopBar { get; private set; }

        /// <summary>Ведро для червяков: в портрете — слева от ящика, в альбоме — под ним.</summary>
        public Rect Bucket { get; private set; }

        /// <summary>Ортографический размер камеры, при котором клетка занимает CellSize пикселей.</summary>
        public float OrthographicSize => ScreenSize.y / (2f * CellSize);

        /// <summary>Мировая точка, которая должна оказаться в центре экрана.</summary>
        public Vector2 CameraPosition => ScreenToWorld(ScreenSize * 0.5f);

        public static BoardLayout Compute(LayoutSpec spec, Vector2 screenSize, Rect safeArea)
        {
            var layout = new BoardLayout(spec, screenSize, safeArea);
            if (layout.IsPortrait)
                layout.ComputePortrait(spec);
            else
                layout.ComputeLandscape(spec);
            return layout;
        }

        public bool TryScreenToCell(Vector2 screen, out Vector2Int cell)
        {
            var local = (screen - Board.min) / CellSize;
            cell = new Vector2Int(Mathf.FloorToInt(local.x), Mathf.FloorToInt(local.y));
            return cell.x >= 0 && cell.y >= 0 && cell.x < Columns && cell.y < Rows;
        }

        public Vector2 CellToScreen(Vector2Int cell) =>
            Board.min + (new Vector2(cell.x, cell.y) + new Vector2(0.5f, 0.5f)) * CellSize;

        public Vector2 CellToWorld(Vector2Int cell) =>
            new Vector2(cell.x - (Columns - 1) * 0.5f, cell.y - (Rows - 1) * 0.5f);

        /// <summary>
        /// Прямоугольник карточки заказа в пикселях: в портрете слоты идут в ряд слева направо,
        /// в альбоме — столбиком сверху вниз.
        /// </summary>
        public Rect OrderSlotRect(int slot, int slots)
        {
            if (IsPortrait)
            {
                var width = Orders.width / slots;
                return new Rect(Orders.xMin + width * slot, Orders.yMin, width, Orders.height);
            }

            var height = Orders.height / slots;
            return new Rect(Orders.xMin, Orders.yMax - height * (slot + 1), Orders.width, height);
        }

        public bool TryScreenToSlot(Vector2 screen, int slots, out int slot)
        {
            for (slot = 0; slot < slots; slot++)
                if (OrderSlotRect(slot, slots).Contains(screen))
                    return true;
            slot = -1;
            return false;
        }

        public Vector2 ScreenToWorld(Vector2 screen) => (screen - Board.center) / CellSize;

        public Vector2 WorldToScreen(Vector2 world) => Board.center + world * CellSize;

        private void ComputePortrait(LayoutSpec spec)
        {
            // Снизу вверх: отступ, ящик, поле, заказы, верхняя полоса, отступ.
            var vertical = 2f * spec.edgeMargin + spec.portraitCrate + Rows + spec.portraitOrders + spec.topBar;
            var horizontal = 2f * spec.edgeMargin + Columns;
            var cell = FitCell(horizontal, vertical);

            var leftover = SafeArea.height - vertical * cell;
            var y = SafeArea.yMin + leftover * 0.5f + spec.edgeMargin * cell;
            var boardWidth = Columns * cell;
            var boardX = SafeArea.center.x - boardWidth * 0.5f;
            var wideX = SafeArea.xMin + spec.edgeMargin * cell;
            var wideWidth = SafeArea.width - 2f * spec.edgeMargin * cell;

            var gap = spec.boardGap * cell;
            Crate = new Rect(boardX, y, boardWidth, spec.portraitCrate * cell - gap);
            Bucket = new Rect(boardX, y, Crate.height, Crate.height);
            y += spec.portraitCrate * cell;
            Board = new Rect(boardX, y, boardWidth, Rows * cell);
            y += Board.height;
            Orders = new Rect(wideX, y + gap, wideWidth, spec.portraitOrders * cell - gap);
            y += spec.portraitOrders * cell;
            TopBar = new Rect(wideX, y, wideWidth, spec.topBar * cell);
        }

        private void ComputeLandscape(LayoutSpec spec)
        {
            // Боковые колонки одной ширины, чтобы поле стояло ровно по центру.
            var side = Mathf.Max(spec.landscapeCrate, spec.landscapeOrders);
            var vertical = 2f * spec.edgeMargin + Rows + spec.topBar;
            var horizontal = 2f * spec.edgeMargin + 2f * side + Columns;
            var cell = FitCell(horizontal, vertical);

            var leftover = SafeArea.height - vertical * cell;
            var y = SafeArea.yMin + leftover * 0.5f + spec.edgeMargin * cell;
            var boardWidth = Columns * cell;
            var boardHeight = Rows * cell;
            var boardX = SafeArea.center.x - boardWidth * 0.5f;
            var sideWidth = side * cell;
            var gap = spec.boardGap * cell;

            Board = new Rect(boardX, y, boardWidth, boardHeight);
            Crate = new Rect(boardX - sideWidth, y, sideWidth - gap, boardHeight);
            var bucket = sideWidth * 0.7f;
            Bucket = new Rect(Crate.center.x - bucket * 0.5f, y, bucket, bucket);
            Orders = new Rect(Board.xMax + gap, y, sideWidth - gap, boardHeight);

            var wideX = SafeArea.xMin + spec.edgeMargin * cell;
            TopBar = new Rect(wideX, Board.yMax, SafeArea.width - 2f * spec.edgeMargin * cell, spec.topBar * cell);
        }

        private float FitCell(float horizontalCells, float verticalCells)
        {
            var cell = Mathf.Min(SafeArea.width / horizontalCells, SafeArea.height / verticalCells);
            CellSize = Mathf.Max(cell, 1f);
            return CellSize;
        }
    }
}
