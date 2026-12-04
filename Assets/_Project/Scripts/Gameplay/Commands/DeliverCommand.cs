using FruitFactory.Gameplay.Board;

namespace FruitFactory.Gameplay.Commands
{
    /// <summary>
    /// Убрать фрукт с поля в заказ: клетка освобождается. Нужен ли фрукт заказу, проверяет OrderService до команды.
    /// В событии To — номер слота заказа, а не клетка.
    /// </summary>
    public readonly struct DeliverCommand : IBoardCommand
    {
        public readonly int Cell;
        public readonly int Slot;

        public DeliverCommand(int cell, int slot)
        {
            Cell = cell;
            Slot = slot;
        }

        public bool CanApply(BoardModel board) => board.InRange(Cell) && board[Cell].IsFruit && Slot >= 0;

        public void Apply(BoardModel board)
        {
            var level = board[Cell].Level;
            board.Set(Cell, Board.Cell.Empty);
            board.Emit(new BoardEvent(BoardEventType.Delivered, Cell, Slot, level));
        }
    }
}
