namespace FruitFactory.Gameplay.Board
{
    /// <summary>
    /// Одно действие над полем. Команды — readonly struct: BoardModel.Apply&lt;T&gt; вызывает их без boxing.
    /// CanApply не меняет модель; Apply вызывается только после успешного CanApply.
    /// </summary>
    public interface IBoardCommand
    {
        bool CanApply(BoardModel board);

        void Apply(BoardModel board);
    }
}
