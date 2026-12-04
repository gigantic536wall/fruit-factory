using System.Text.RegularExpressions;
using FruitFactory.Core.Pooling;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace FruitFactory.Tests.EditMode
{
    public class PrefabPoolTests
    {
        private GameObject _prefab;
        private GameObject _root;

        [SetUp]
        public void SetUp()
        {
            _prefab = new GameObject("FruitPrefab", typeof(SpriteRenderer));
            _root = new GameObject("PoolRoot");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
            Object.DestroyImmediate(_prefab);
        }

        private PrefabPool<SpriteRenderer> NewPool(int prewarm) =>
            new PrefabPool<SpriteRenderer>(_prefab.GetComponent<SpriteRenderer>(), _root.transform, prewarm);

        [Test]
        public void Prewarm_CreatesInactiveInstancesUnderRoot()
        {
            var pool = NewPool(5);

            Assert.AreEqual(5, pool.CountInactive);
            Assert.AreEqual(0, pool.CountActive);
            Assert.AreEqual(5, _root.transform.childCount);
            foreach (Transform child in _root.transform)
                Assert.IsFalse(child.gameObject.activeSelf);
        }

        [Test]
        public void Get_ActivatesAndReusesReleased()
        {
            var pool = NewPool(1);

            var first = pool.Get();
            Assert.IsTrue(first.gameObject.activeSelf);
            Assert.AreEqual(1, pool.CountActive);

            pool.Release(first);
            Assert.IsFalse(first.gameObject.activeSelf);

            var second = pool.Get();
            Assert.AreSame(first, second);
            Assert.AreEqual(1, _root.transform.childCount);
        }

        [Test]
        public void Release_ReturnsUnderRoot()
        {
            var pool = NewPool(1);
            var other = new GameObject("Board");
            try
            {
                var item = pool.Get();
                item.transform.SetParent(other.transform, false);

                pool.Release(item);

                Assert.AreSame(_root.transform, item.transform.parent);
            }
            finally
            {
                Object.DestroyImmediate(other);
            }
        }

        [Test]
        public void Get_WhenEmpty_CreatesNewAndWarns()
        {
            var pool = NewPool(0);

            LogAssert.Expect(LogType.Warning, new Regex("пул пуст"));
            var item = pool.Get();

            Assert.IsNotNull(item);
            Assert.AreEqual(1, pool.CountActive);
        }

        [Test]
        public void DoubleRelease_IsIgnoredWithWarning()
        {
            var pool = NewPool(1);
            var item = pool.Get();
            pool.Release(item);

            LogAssert.Expect(LogType.Warning, new Regex("уже возвращён"));
            pool.Release(item);

            Assert.AreEqual(1, pool.CountInactive);
            Assert.AreEqual(0, pool.CountActive);
        }

        [Test]
        public void NullPrefab_Throws()
        {
            Assert.Throws<System.ArgumentNullException>(() =>
                new PrefabPool<SpriteRenderer>(null, _root.transform));
        }
    }
}
