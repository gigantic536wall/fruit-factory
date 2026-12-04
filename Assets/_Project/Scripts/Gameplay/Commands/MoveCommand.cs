using FruitFactory.Gameplay.Board;

namespace FruitFactory.Gameplay.Commands
{
    /// <summary>Переставить фрукт на пустую клетку. Бесплатно: ход тратит только ящик.</summary>
    public readonly struct MoveCommand : IBoardCommand
    {
        public readonly int From;
        public readonly int To;

        public MoveCommand(int from, int to)
        {
            From = from;
            To = to;
        }

        public bool CanApply(BoardModel board) =>
            From != To && board.InRange(From) && board.InRange(To) && board[From].IsFruit && board[To].IsEmpty;

        public void Apply(BoardModel board)
        {
            var fruit = board[From];
            board.Set(To, fruit);
            board.Set(From, Cell.Empty);
            board.Emit(new BoardEvent(BoardEventType.Moved, From, To, fruit.Level));
        }
    }
}
