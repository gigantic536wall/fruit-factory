namespace FruitFactory.Gameplay.Data
{
    /// <summary>Что меняет уровень цеха. Значения абсолютные для этого уровня, а не прибавка к предыдущему.</summary>
    public enum StationEffectKind
    {
        /// <summary>Шанс b + 1 у ящика (0…1).</summary>
        CrateP2 = 0,
        /// <summary>Шанс b + 2 у ящика (0…1).</summary>
        CrateP3 = 1,
        /// <summary>Ходов в начале каждого уровня.</summary>
        StartMoves = 2,
        /// <summary>Уровень Сокового цеха: какие рецепты открыты и их доля в заказах.</summary>
        RecipeTier = 3,
        /// <summary>Бонус к монетам за заказы (0,1 = +10 %).</summary>
        OrderBonus = 4,
        /// <summary>Червяку нужно на столько ходов больше, чтобы съесть фрукт.</summary>
        FruitHp = 5,
    }
}
