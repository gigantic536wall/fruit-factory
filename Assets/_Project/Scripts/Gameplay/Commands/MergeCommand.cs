using FruitFactory.Gameplay.Board;

namespace FruitFactory.Gameplay.Commands
{
    /// <summary>
    /// Слить фрукт из From с таким же в To: в To — следующая ступень, From пустеет.
    /// Итог (взрыв последней ступени, «сочное» поглощение третьего) решает MergeRules.
    /// </summary>
    public readonly struct MergeCommand : IBoardCommand
    {
        public readonly int From;
        public readonly int To;
        private readonly MergeRules _rules;

        public MergeCommand(int from, int to, MergeRules rules)
        {
            From = from;
            To = to;
            _rules = rules;
        }

        public bool CanApply(BoardModel board) => _rules != null && _rules.CanMerge(board, From, To);

        public void Apply(BoardModel board)
        {
            var level = board[To].Level;
            var outcome = _rules.Resolve(board, From, To);

            board.Set(From, Cell.Empty);
            if (outcome.IsTop)
            {
                board.Set(To, Cell.Empty);
                board.Emit(new BoardEvent(BoardEventType.TopMerged, From, To, level));
                return;
            }

            board.Set(To, Cell.Fruit(outcome.NewLevel));
            board.Emit(new BoardEvent(BoardEventType.Merged, From, To, outcome.NewLevel, level));

            if (outcome.Absorbed >= 0)
            {
                board.Set(outcome.Absorbed, Cell.Empty);
                board.Emit(new BoardEvent(BoardEventType.Absorbed, outcome.Absorbed, To, outcome.NewLevel, level));
            }
        }
    }
}
