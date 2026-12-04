namespace FruitFactory.Gameplay.Simulation
{
    /// <summary>Модель игрока для BalanceSimulator (раздел 6 плана): вероятности ошибок на одно решение.</summary>
    public sealed class PlayerProfile
    {
        public static readonly PlayerProfile Novice = new PlayerProfile("Новичок", 0.20f, 0.15f, 0.30f);
        public static readonly PlayerProfile Average = new PlayerProfile("Средний", 0.08f, 0.05f, 0.10f);
        public static readonly PlayerProfile Expert = new PlayerProfile("Опытный", 0f, 0f, 0f);

        public PlayerProfile(string name, float mergeNeeded, float mergeAboveOrders, float delayMerges)
        {
            Name = name;
            MergeNeeded = mergeNeeded;
            MergeAboveOrders = mergeAboveOrders;
            DelayMerges = delayMerges;
        }

        public string Name { get; }

        /// <summary>Сливает фрукты, нужные заказу, вместо того чтобы сдать.</summary>
        public float MergeNeeded { get; }

        /// <summary>Сливает пару, которая даёт фрукт выше всех заказов.</summary>
        public float MergeAboveOrders { get; }

        /// <summary>Тапает по ящику, хотя есть полезное слияние.</summary>
        public float DelayMerges { get; }
    }
}
