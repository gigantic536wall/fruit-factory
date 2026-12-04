namespace FruitFactory.Gameplay.Crate
{
    public enum CrateResult
    {
        Spawned = 0,
        /// <summary>Свободных клеток нет: ящик вздрагивает, ход не списывается.</summary>
        BoardFull = 1,
        NoMoves = 2,
    }
}
