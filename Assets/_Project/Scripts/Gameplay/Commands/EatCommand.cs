using FruitFactory.Gameplay.Board;

namespace FruitFactory.Gameplay.Commands
{
    /// <summary>Червяк доел фрукт в клетке: клетка освобождается. Решение «доел» принимает PestService.</summary>
    public readonly struct EatCommand : IBoardCommand
    {
        public readonly int Cell;

        public EatCommand(int cell)
        {
            Cell = cell;
        }

        public bool CanApply(BoardModel board) => board.InRange(Cell) && board[Cell].IsFruit;

        public void Apply(BoardModel board)
        {
            var level = board[Cell].Level;
            board.Set(Cell, Board.Cell.Empty);
            board.Emit(new BoardEvent(BoardEventType.Eaten, Cell, Cell, level));
        }
    }
}
