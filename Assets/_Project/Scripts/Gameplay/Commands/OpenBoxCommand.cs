using FruitFactory.Gameplay.Board;

namespace FruitFactory.Gameplay.Commands
{
    /// <summary>Открыть ящик-препятствие: внутри фрукт — он остаётся в клетке, пусто — клетка освобождается.</summary>
    public readonly struct OpenBoxCommand : IBoardCommand
    {
        public readonly int Cell;

        public OpenBoxCommand(int cell)
        {
            Cell = cell;
        }

        public bool CanApply(BoardModel board) => board.InRange(Cell) && board[Cell].IsBox;

        public void Apply(BoardModel board)
        {
            var hidden = board[Cell].Level;
            board.Set(Cell, hidden > 0 ? Board.Cell.Fruit(hidden) : Board.Cell.Empty);
            board.Emit(new BoardEvent(BoardEventType.BoxOpened, -1, Cell, hidden));
        }
    }
}
