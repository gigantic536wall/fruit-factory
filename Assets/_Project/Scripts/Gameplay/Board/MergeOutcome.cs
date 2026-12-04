namespace FruitFactory.Gameplay.Board
{
    /// <summary>Итог слияния, решённый MergeRules до изменения поля.</summary>
    public readonly struct MergeOutcome
    {
        public readonly bool IsTop;
        public readonly int NewLevel;
        public readonly int Absorbed;

        public MergeOutcome(bool isTop, int newLevel, int absorbed)
        {
            IsTop = isTop;
            NewLevel = newLevel;
            Absorbed = absorbed;
        }
    }
}
