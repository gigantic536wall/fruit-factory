using FruitFactory.Gameplay.Board;

namespace FruitFactory.Gameplay.Commands
{
    /// <summary>Положить фрукт в пустую клетку (ящик выдаёт фрукт, стартовая раскладка).</summary>
    public readonly struct SpawnCommand : IBoardCommand
    {
        public readonly int Cell;
        public readonly int Level;

        public SpawnCommand(int cell, int level)
        {
            Cell = cell;
            Level = level;
        }

        public bool CanApply(BoardModel board) =>
            board.InRange(Cell) && board[Cell].IsEmpty && Level >= 1 && Level <= board.MaxLevel;

        public void Apply(BoardModel board)
        {
            board.Set(Cell, Board.Cell.Fruit(Level));
            board.Emit(new BoardEvent(BoardEventType.Spawned, -1, Cell, Level));
        }
    }
}
