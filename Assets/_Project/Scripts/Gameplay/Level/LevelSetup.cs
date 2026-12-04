using FruitFactory.Gameplay.Data;

namespace FruitFactory.Gameplay.Level
{
    /// <summary>Всё, что нужно для старта попытки: собирает LevelFactory из LevelCurve.</summary>
    public sealed class LevelSetup
    {
        public int Level;
        public int Attempt;
        public ulong Seed;
        public int Moves;
        public int Orders;
        public int BaseLevel;
        public int OrderMinLevel;
        public int OrderMaxLevel;
        public int Boxes;
        public int StartFruits;
        public bool Hard;

        /// <summary>Шанс, что тап по ящику приведёт червяка; 0 — червяков нет.</summary>
        public float WormChance;

        /// <summary>Шанс, что червяков сразу два.</summary>
        public float WormDouble;

        /// <summary>Сколько ходов червяк ест фрукт (без Теплицы).</summary>
        public int WormEatMoves = 3;

        /// <summary>Больше червяков на поле не появляется.</summary>
        public int WormMax;

        /// <summary>Обучающий уровень: раскладка и заказы из данных, а не из seed. null — обычный уровень.</summary>
        public TutorialLevelData Tutorial;
    }
}
