namespace FruitFactory.Gameplay.Factory
{
    /// <summary>Что даёт фабрика игре прямо сейчас: шансы ящика, бонус ходов, рецепты, бонус Витрины, HP фруктов.</summary>
    public readonly struct FactoryEffects
    {
        public readonly float CrateP2;
        public readonly float CrateP3;
        public readonly int ExtraMoves;
        public readonly int RecipeTier;
        public readonly float OrderBonus;

        /// <summary>Теплица: червяку нужно на столько ходов больше, чтобы съесть фрукт.</summary>
        public readonly int FruitHp;

        public FactoryEffects(float crateP2, float crateP3, int extraMoves, int recipeTier, float orderBonus,
            int fruitHp = 0)
        {
            CrateP2 = crateP2;
            CrateP3 = crateP3;
            ExtraMoves = extraMoves;
            RecipeTier = recipeTier;
            OrderBonus = orderBonus;
            FruitHp = fruitHp;
        }

        public override string ToString() =>
            $"p2 {CrateP2:0.##} p3 {CrateP3:0.##} +{ExtraMoves} ходов, рецепты {RecipeTier}, Витрина +{OrderBonus:P0}, Теплица +{FruitHp}";
    }
}
