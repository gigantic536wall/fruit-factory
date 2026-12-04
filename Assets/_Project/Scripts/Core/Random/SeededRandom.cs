using System;
using System.Collections.Generic;

namespace FruitFactory.Core.Random
{
    /// <summary>
    /// Детерминированный генератор xorshift64* — единственный источник случайности в геймплее.
    /// Одно и то же зерно даёт ту же последовательность на любой платформе; State сохраняется
    /// в снимок уровня, и после загрузки ящик продолжает ту же последовательность.
    /// </summary>
    public sealed class SeededRandom
    {
        private const ulong Multiplier = 0x2545F4914F6CDD1DUL;
        private const float FloatUnit = 1f / (1 << 24);

        private ulong _state;

        public SeededRandom(ulong seed)
        {
            _state = SplitMix64(seed);
            if (_state == 0)
                _state = Multiplier; // xorshift из нуля не выходит
        }

        private SeededRandom()
        {
        }

        /// <summary>Внутреннее состояние для сохранения; восстанавливается через FromState.</summary>
        public ulong State => _state;

        public static SeededRandom FromState(ulong state)
        {
            if (state == 0)
                throw new ArgumentException("Состояние генератора не может быть нулём.", nameof(state));
            return new SeededRandom { _state = state };
        }

        /// <summary>Зерно попытки из номера уровня и номера попытки.</summary>
        public static ulong SeedFrom(int level, int attempt) =>
            SplitMix64(((ulong)(uint)level << 32) | (uint)attempt);

        public uint NextUInt()
        {
            var x = _state;
            x ^= x >> 12;
            x ^= x << 25;
            x ^= x >> 27;
            _state = x;
            return (uint)((x * Multiplier) >> 32);
        }

        /// <summary>Число в [0, 1).</summary>
        public float NextFloat() => (NextUInt() >> 8) * FloatUnit;

        /// <summary>Целое в [minInclusive, maxExclusive).</summary>
        public int Range(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive)
                throw new ArgumentOutOfRangeException(nameof(maxExclusive), $"Пустой диапазон [{minInclusive}, {maxExclusive}).");

            var span = (ulong)((long)maxExclusive - minInclusive);
            return (int)(minInclusive + (long)((NextUInt() * span) >> 32));
        }

        /// <summary>Число в [min, max).</summary>
        public float Range(float min, float max) => min + (max - min) * NextFloat();

        /// <summary>
        /// Индекс по весам: вероятность пропорциональна весу. Веса ≤ 0 никогда не выпадают.
        /// Если положительных весов нет — возвращает -1.
        /// </summary>
        public int WeightedIndex(IReadOnlyList<float> weights)
        {
            var total = 0f;
            for (var i = 0; i < weights.Count; i++)
                if (weights[i] > 0f)
                    total += weights[i];

            if (total <= 0f)
                return -1;

            var roll = NextFloat() * total;
            var last = -1;
            for (var i = 0; i < weights.Count; i++)
            {
                var w = weights[i];
                if (w <= 0f)
                    continue;
                if (roll < w)
                    return i;
                roll -= w;
                last = i;
            }

            // Ошибка округления float: отдаём последний положительный вес.
            return last;
        }

        private static ulong SplitMix64(ulong x)
        {
            x += 0x9E3779B97F4A7C15UL;
            x = (x ^ (x >> 30)) * 0xBF58476D1CE4E5B9UL;
            x = (x ^ (x >> 27)) * 0x94D049BB133111EBUL;
            return x ^ (x >> 31);
        }
    }
}
