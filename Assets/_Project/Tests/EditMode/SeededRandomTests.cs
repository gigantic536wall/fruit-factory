using System;
using System.Collections.Generic;
using FruitFactory.Core.Random;
using NUnit.Framework;

namespace FruitFactory.Tests.EditMode
{
    public class SeededRandomTests
    {
        [Test]
        public void GoldenSequence_MatchesReferenceImplementation()
        {
            // Значения посчитаны независимой реализацией на Python. Если тест упал —
            // поменялся алгоритм, и старые сохранения и seed-баги перестанут воспроизводиться.
            var rng = new SeededRandom(42);

            Assert.AreEqual(833678567u, rng.NextUInt());
            Assert.AreEqual(2416485297u, rng.NextUInt());
            Assert.AreEqual(2087809963u, rng.NextUInt());
            Assert.AreEqual(7127575882015543035UL, rng.State);
        }

        [Test]
        public void GoldenRange_MatchesReferenceImplementation()
        {
            var rng = new SeededRandom(7);
            var expected = new[] { 0, 2, 3, 5, 6, 6, 4, 6 };

            foreach (var value in expected)
                Assert.AreEqual(value, rng.Range(0, 10));
        }

        [Test]
        public void SameSeed_SameSequence()
        {
            var a = new SeededRandom(123456);
            var b = new SeededRandom(123456);

            for (var i = 0; i < 1000; i++)
                Assert.AreEqual(a.NextUInt(), b.NextUInt(), $"Расхождение на шаге {i}");
        }

        [Test]
        public void DifferentSeeds_DifferentSequences()
        {
            var a = new SeededRandom(1);
            var b = new SeededRandom(2);
            var same = 0;
            for (var i = 0; i < 100; i++)
                if (a.NextUInt() == b.NextUInt())
                    same++;

            Assert.Less(same, 3);
        }

        [Test]
        public void ZeroSeed_IsValid()
        {
            var rng = new SeededRandom(0);
            var distinct = new HashSet<uint>();
            for (var i = 0; i < 100; i++)
                distinct.Add(rng.NextUInt());

            Assert.Greater(distinct.Count, 95);
        }

        [Test]
        public void FromState_ContinuesSameSequence()
        {
            var original = new SeededRandom(2026);
            for (var i = 0; i < 17; i++)
                original.NextUInt();

            var restored = SeededRandom.FromState(original.State);

            for (var i = 0; i < 100; i++)
                Assert.AreEqual(original.NextFloat(), restored.NextFloat());
        }

        [Test]
        public void FromState_RejectsZero()
        {
            Assert.Throws<ArgumentException>(() => SeededRandom.FromState(0));
        }

        [Test]
        public void SeedFrom_DependsOnOrderOfArguments()
        {
            Assert.AreEqual(12929899232056340514UL, SeededRandom.SeedFrom(1, 2));
            Assert.AreEqual(14160868677571091529UL, SeededRandom.SeedFrom(2, 1));
            Assert.AreNotEqual(SeededRandom.SeedFrom(5, 1), SeededRandom.SeedFrom(5, 2));
        }

        [Test]
        public void NextFloat_IsInHalfOpenUnitInterval()
        {
            var rng = new SeededRandom(99);
            for (var i = 0; i < 10000; i++)
            {
                var f = rng.NextFloat();
                Assert.GreaterOrEqual(f, 0f);
                Assert.Less(f, 1f);
            }
        }

        [Test]
        public void RangeInt_CoversBounds_AndNeverReachesMax()
        {
            var rng = new SeededRandom(5);
            var seen = new bool[5];
            for (var i = 0; i < 2000; i++)
            {
                var v = rng.Range(3, 8);
                Assert.That(v, NUnit.Framework.Is.InRange(3, 7));
                seen[v - 3] = true;
            }

            CollectionAssert.DoesNotContain(seen, false);
        }

        [Test]
        public void RangeInt_SingleValue_AndNegativeBounds()
        {
            var rng = new SeededRandom(5);

            Assert.AreEqual(4, rng.Range(4, 5));
            for (var i = 0; i < 200; i++)
                Assert.That(rng.Range(-3, 0), NUnit.Framework.Is.InRange(-3, -1));
        }

        [Test]
        public void RangeInt_EmptyRange_Throws()
        {
            var rng = new SeededRandom(5);

            Assert.Throws<ArgumentOutOfRangeException>(() => rng.Range(3, 3));
            Assert.Throws<ArgumentOutOfRangeException>(() => rng.Range(5, 2));
        }

        [Test]
        public void RangeFloat_StaysInBounds()
        {
            var rng = new SeededRandom(8);
            for (var i = 0; i < 1000; i++)
                Assert.That(rng.Range(-2f, 3f), NUnit.Framework.Is.InRange(-2f, 3f));
        }

        [Test]
        public void WeightedIndex_FollowsWeights()
        {
            var rng = new SeededRandom(11);
            var weights = new[] { 1f, 3f };
            var hits = new int[2];
            const int samples = 20000;
            for (var i = 0; i < samples; i++)
                hits[rng.WeightedIndex(weights)]++;

            Assert.AreEqual(0.25, hits[0] / (double)samples, 0.02);
            Assert.AreEqual(0.75, hits[1] / (double)samples, 0.02);
        }

        [Test]
        public void WeightedIndex_SkipsZeroAndNegativeWeights()
        {
            var rng = new SeededRandom(12);
            var weights = new List<float> { 0f, 2f, -1f, 1f, 0f };
            for (var i = 0; i < 2000; i++)
            {
                var index = rng.WeightedIndex(weights);
                Assert.That(index == 1 || index == 3, $"Выпал индекс {index}");
            }
        }

        [Test]
        public void WeightedIndex_NoPositiveWeights_ReturnsMinusOne()
        {
            var rng = new SeededRandom(13);

            Assert.AreEqual(-1, rng.WeightedIndex(new float[0]));
            Assert.AreEqual(-1, rng.WeightedIndex(new[] { 0f, -2f }));
        }
    }
}
