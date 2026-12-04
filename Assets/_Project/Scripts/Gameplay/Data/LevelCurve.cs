using System;
using UnityEngine;

namespace FruitFactory.Gameplay.Data
{
    /// <summary>Кривая уровней: полосы (что даёт ящик, какие фрукты в заказах) и строка на каждый уровень.</summary>
    [CreateAssetMenu(menuName = "FruitFactory/Level Curve", fileName = "LevelCurve")]
    public sealed class LevelCurve : ScriptableObject
    {
        [Serializable]
        public sealed class Band
        {
            [Tooltip("С какого уровня действует полоса; полосы отсортированы по возрастанию.")]
            [Min(1)] public int fromLevel = 1;
            [Tooltip("Ступень фрукта, который даёт ящик (b): 1 — вишня, 2 — клубника, 3 — слива.")]
            [Min(1)] public int baseLevel = 1;
            [Tooltip("Ступени фруктов в заказах: от…")]
            [Min(1)] public int orderMinLevel = 3;
            [Tooltip("…до (включительно).")]
            [Min(1)] public int orderMaxLevel = 4;
        }

        [Serializable]
        public sealed class Row
        {
            [Tooltip("Ходы без бонуса Склада; пересчитывает BalanceSimulator.")]
            [Min(1)] public int moves = 20;
            [Min(1)] public int orders = 2;
            [Tooltip("Ящики-препятствия на старте.")]
            [Min(0)] public int boxes;
            [Tooltip("Стартовые фрукты на поле.")]
            [Min(0)] public int startFruits = 3;
            [Tooltip("Сложный уровень (каждый 10-й).")]
            public bool hard;
        }

        public Band[] bands = Array.Empty<Band>();

        [Tooltip("Индекс = номер уровня − 1. После последней строки — плато: она повторяется с новыми seed.")]
        public Row[] rows = Array.Empty<Row>();

        public Band BandFor(int level)
        {
            var result = bands[0];
            for (var i = 1; i < bands.Length; i++)
                if (level >= bands[i].fromLevel)
                    result = bands[i];
            return result;
        }

        public Row RowFor(int level) => rows[Mathf.Clamp(level, 1, rows.Length) - 1];
    }
}
