using System;
using UnityEngine;

namespace FruitFactory.Gameplay.Data
{
    /// <summary>
    /// Червяки по полосам уровней: с каким шансом появляются вместе с фруктом из ящика, сколько сразу,
    /// сколько ходов едят фрукт и сколько их может быть на поле. На обучающих уровнях червяков нет.
    /// </summary>
    [CreateAssetMenu(menuName = "FruitFactory/Worm Config", fileName = "WormConfig")]
    public sealed class WormConfig : ScriptableObject
    {
        [Serializable]
        public sealed class Band
        {
            [Min(1)] public int fromLevel = 1;
            [Tooltip("Шанс, что тап по ящику приведёт червяка (0…1).")]
            [Range(0f, 1f)] public float spawnChance;
            [Tooltip("Шанс, что червяков сразу два.")]
            [Range(0f, 1f)] public float doubleChance;
            [Tooltip("Сколько ходов червяк ест фрукт (без Теплицы).")]
            [Min(1)] public int eatMoves = 3;
            [Tooltip("Больше червяков на поле не появляется.")]
            [Min(1)] public int maxOnBoard = 1;
        }

        public Band[] bands = Array.Empty<Band>();

        [Tooltip("На сложных уровнях (каждый 10-й) шанс появления умножается на это.")]
        [Min(1f)] public float hardChanceMultiplier = 1.5f;

        /// <summary>Полоса для уровня; null — червяков на этом уровне нет.</summary>
        public Band BandFor(int level)
        {
            Band result = null;
            foreach (var band in bands)
                if (band != null && level >= band.fromLevel)
                    result = band;
            return result;
        }
    }
}
