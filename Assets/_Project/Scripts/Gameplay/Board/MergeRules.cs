namespace FruitFactory.Gameplay.Board
{
    /// <summary>
    /// Правила слияния: сливаются только два одинаковых фрукта; из последней ступени — «фруктовый взрыв»
    /// (обе клетки пустеют). При JuicyMerge третий такой же фрукт рядом с целью вливается тоже.
    /// Вид и DragController решений не принимают — только спрашивают здесь.
    /// </summary>
    public sealed class MergeRules
    {
        // Порядок поиска третьего фрукта фиксирован: вверх, вправо, вниз, влево.
        private static readonly int[] NeighborDx = { 0, 1, 0, -1 };
        private static readonly int[] NeighborDy = { 1, 0, -1, 0 };

        public MergeRules(bool juicyMerge)
        {
            JuicyMerge = juicyMerge;
        }

        /// <summary>Меняется на лету debug-переключателем для плейтеста среза (Ф3, 3.5).</summary>
        public bool JuicyMerge { get; set; }

        public bool CanMerge(BoardModel board, int from, int to)
        {
            if (from == to || !board.InRange(from) || !board.InRange(to))
                return false;
            var a = board[from];
            var b = board[to];
            return a.IsFruit && b.IsFruit && a.Level == b.Level;
        }

        public MergeOutcome Resolve(BoardModel board, int from, int to)
        {
            var level = board[to].Level;
            if (level >= board.MaxLevel)
                return new MergeOutcome(true, level, -1);

            var absorbed = JuicyMerge ? FindThird(board, from, to, level) : -1;
            return new MergeOutcome(false, level + 1, absorbed);
        }

        private static int FindThird(BoardModel board, int from, int to, int level)
        {
            var x = board.X(to);
            var y = board.Y(to);
            for (var i = 0; i < NeighborDx.Length; i++)
            {
                var nx = x + NeighborDx[i];
                var ny = y + NeighborDy[i];
                if (nx < 0 || ny < 0 || nx >= board.Columns || ny >= board.Rows)
                    continue;
                var index = board.Index(nx, ny);
                if (index == from)
                    continue;
                var cell = board[index];
                if (cell.IsFruit && cell.Level == level)
                    return index;
            }

            return -1;
        }
    }
}
