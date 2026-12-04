namespace FruitFactory.Gameplay.Level
{
    public enum LevelState
    {
        Menu = 0,
        /// <summary>Карточка уровня: число заказов и ходов, «Начать».</summary>
        Intro = 1,
        Playing = 2,
        Won = 3,
        /// <summary>Ходы кончились и слить больше нечего: «+5 ходов» или «Заново».</summary>
        OutOfMoves = 4,
    }
}
