using FruitFactory.Gameplay.View;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace FruitFactory.Tests.EditMode
{
    /// <summary>Сочность: вспышка и 6–10 капель на слияние, всё гаснет само, кадр без аллокаций.</summary>
    public class JuiceTests
    {
        private GameObject _root;
        private Sprite _sprite;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("JuiceTestRoot");
            _sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.one * 0.5f);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
            Object.DestroyImmediate(_sprite);
        }

        [Test]
        public void MergeFx_Play_LaunchesFlashAndSixToTenDrops_ThenAllFade()
        {
            var fx = new MergeFx(_root.transform, _sprite, 48, 4, 7);

            for (var i = 0; i < 20; i++)
            {
                fx.Play(Vector2.zero, Color.red);
                var alive = fx.AliveCount;
                Assert.That(alive, Is.InRange(1 + 6, 1 + 10));
                for (var t = 0; t < 60; t++)
                    fx.Tick(1f / 60f);
                Assert.AreEqual(0, fx.AliveCount);
            }
        }

        [Test]
        public void MergeFx_PoolFull_DoesNotThrowOrGrow()
        {
            var fx = new MergeFx(_root.transform, _sprite, 8, 1, 7);

            for (var i = 0; i < 5; i++)
                fx.Play(Vector2.zero, Color.green);

            Assert.LessOrEqual(fx.AliveCount, 9);
            Assert.AreEqual(9, _root.transform.GetChild(0).childCount);
        }

        [Test]
        public void MergeFx_Tick_DoesNotAllocate()
        {
            var fx = new MergeFx(_root.transform, _sprite, 48, 4, 7);
            fx.Play(Vector2.zero, Color.red);
            fx.Tick(0.01f);

            Assert.That(() => fx.Tick(0.016f), Is.Not.AllocatingGCMemory());
        }
    }
}
