using FruitFactory.Gameplay.Board;

namespace FruitFactory.Gameplay.Commands
{
    /// <summary>Поменять местами два разных фрукта (одинаковые не меняются — они сливаются).</summary>
    public readonly struct SwapCommand : IBoardCommand
    {
        public readonly int From;
        public readonly int To;

        public SwapCommand(int from, int to)
        {
            From = from;
            To = to;
        }

        public bool CanApply(BoardModel board)
        {
            if (From == To || !board.InRange(From) || !board.InRange(To))
                return false;
            var a = board[From];
            var b = board[To];
            return a.IsFruit && b.IsFruit && a.Level != b.Level;
        }

        public void Apply(BoardModel board)
        {
            var a = board[From];
            var b = board[To];
            board.Set(From, b);
            board.Set(To, a);
            board.Emit(new BoardEvent(BoardEventType.Swapped, From, To, a.Level, b.Level));
        }
    }
}
