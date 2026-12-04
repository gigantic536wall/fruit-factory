using System.Collections.Generic;
using FruitFactory.Core;
using FruitFactory.Core.Ticking;
using FruitFactory.Core.Tweening;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace FruitFactory.Tests.EditMode
{
    public class TweenRunnerTests
    {
        private const float Eps = 1e-4f;

        private readonly List<GameObject> _objects = new List<GameObject>();
        private TweenRunner _tweens;

        [SetUp]
        public void SetUp() => _tweens = new TweenRunner(4);

        [TearDown]
        public void TearDown()
        {
            foreach (var go in _objects)
                if (go != null)
                    Object.DestroyImmediate(go);
            _objects.Clear();
        }

        private Transform NewTarget()
        {
            var go = new GameObject("Tween");
            _objects.Add(go);
            return go.transform;
        }

        [Test]
        public void MoveTo_Linear_IsHalfwayAtHalfTime_AndExactAtEnd()
        {
            var t = NewTarget();
            _tweens.MoveTo(t, new Vector3(10f, 0f, 0f), 1f, Ease.Linear);

            _tweens.Tick(0.5f);
            Assert.AreEqual(5f, t.localPosition.x, Eps);

            _tweens.Tick(0.5f);
            Assert.AreEqual(10f, t.localPosition.x, Eps);
            Assert.AreEqual(0, _tweens.ActiveCount);
        }

        [Test]
        public void OutQuad_IsAheadOfLinear()
        {
            var t = NewTarget();
            _tweens.MoveTo(t, new Vector3(1f, 0f, 0f), 1f, Ease.OutQuad);

            _tweens.Tick(0.5f);

            Assert.AreEqual(0.75f, t.localPosition.x, Eps);
        }

        [Test]
        public void Easing_StartsAtZero_EndsAtOne()
        {
            foreach (Ease ease in System.Enum.GetValues(typeof(Ease)))
            {
                Assert.AreEqual(0f, Easing.Evaluate(ease, 0f), Eps, ease.ToString());
                Assert.AreEqual(1f, Easing.Evaluate(ease, 1f), Eps, ease.ToString());
            }

            Assert.Greater(Easing.Evaluate(Ease.OutBack, 0.7f), 1f, "OutBack должен перелетать цель");
        }

        [Test]
        public void ScaleTo_And_FadeTo_ReachTargets()
        {
            var t = NewTarget();
            var sprite = t.gameObject.AddComponent<SpriteRenderer>();
            _tweens.ScaleTo(t, Vector3.one * 1.2f, 0.18f);
            _tweens.FadeTo(sprite, 0f, 0.18f);

            _tweens.Tick(0.2f);

            Assert.AreEqual(1.2f, t.localScale.x, Eps);
            Assert.AreEqual(0f, sprite.color.a, Eps);
        }

        [Test]
        public void OnComplete_CalledOnce()
        {
            var t = NewTarget();
            var calls = 0;
            _tweens.MoveTo(t, Vector3.up, 0.1f, onComplete: () => calls++);

            _tweens.Tick(0.2f);
            _tweens.Tick(0.2f);

            Assert.AreEqual(1, calls);
        }

        [Test]
        public void LockKey_IsLockedUntilFinished()
        {
            var t = NewTarget();
            _tweens.MoveTo(t, Vector3.up, 0.18f, lockKey: 12);

            Assert.IsTrue(_tweens.IsLocked(12));
            Assert.IsFalse(_tweens.IsLocked(13));
            Assert.IsFalse(_tweens.IsLocked(TweenRunner.NoLock));

            _tweens.Tick(0.2f);

            Assert.IsFalse(_tweens.IsLocked(12));
        }

        [Test]
        public void SameKindOnSameTarget_ReplacesPrevious()
        {
            var t = NewTarget();
            var firstCompleted = false;
            _tweens.MoveTo(t, new Vector3(10f, 0f, 0f), 1f, Ease.Linear, onComplete: () => firstCompleted = true);
            _tweens.Tick(0.5f);

            _tweens.MoveTo(t, Vector3.zero, 1f, Ease.Linear);
            Assert.AreEqual(1, _tweens.ActiveCount);

            _tweens.Tick(1f);
            Assert.AreEqual(0f, t.localPosition.x, Eps);
            Assert.IsFalse(firstCompleted);
        }

        [Test]
        public void Kill_Stops_KillWithComplete_JumpsToEnd()
        {
            var a = NewTarget();
            var b = NewTarget();
            var idA = _tweens.MoveTo(a, Vector3.right, 1f, Ease.Linear);
            var idB = _tweens.MoveTo(b, Vector3.right, 1f, Ease.Linear);
            _tweens.Tick(0.25f);

            _tweens.Kill(idA);
            _tweens.Kill(idB, complete: true);
            _tweens.Tick(1f);

            Assert.AreEqual(0.25f, a.localPosition.x, Eps);
            Assert.AreEqual(1f, b.localPosition.x, Eps);
        }

        [Test]
        public void KillTarget_StopsAllTweensOfObject()
        {
            var t = NewTarget();
            _tweens.MoveTo(t, Vector3.right, 1f);
            _tweens.ScaleTo(t, Vector3.zero, 1f);

            _tweens.KillTarget(t);

            Assert.AreEqual(0, _tweens.ActiveCount);
        }

        [Test]
        public void DestroyedTarget_IsDroppedWithoutError()
        {
            var t = NewTarget();
            var calls = 0;
            _tweens.MoveTo(t, Vector3.right, 1f, onComplete: () => calls++);
            Object.DestroyImmediate(t.gameObject);

            _tweens.Tick(2f);

            Assert.AreEqual(0, _tweens.ActiveCount);
            Assert.AreEqual(0, calls);
        }

        [Test]
        public void Pause_FreezesTween_AndResumesFromSamePoint()
        {
            var go = new GameObject("Runner");
            _objects.Add(go);
            var runner = go.AddComponent<TickRunner>();
            var pause = new PauseService();
            runner.Init(pause);
            runner.Register(_tweens, TickPhase.Tween);

            var t = NewTarget();
            _tweens.MoveTo(t, new Vector3(1f, 0f, 0f), 1f, Ease.Linear);

            runner.RunFrame(0.05f);
            runner.RunFrame(0.05f);
            Assert.AreEqual(0.1f, t.localPosition.x, Eps);

            pause.Pause(PauseReason.Ad);
            runner.RunFrame(0.05f);
            runner.RunFrame(0.05f);
            Assert.AreEqual(0.1f, t.localPosition.x, Eps);

            pause.Resume(PauseReason.Ad);
            runner.RunFrame(0.05f);
            Assert.AreEqual(0.15f, t.localPosition.x, Eps);
        }

        [Test]
        public void Capacity_GrowsBeyondInitial()
        {
            for (var i = 0; i < 10; i++)
                _tweens.MoveTo(NewTarget(), Vector3.one, 1f);

            Assert.AreEqual(10, _tweens.ActiveCount);
        }

        [Test]
        public void Tick_DoesNotAllocate()
        {
            var sprite = NewTarget().gameObject.AddComponent<SpriteRenderer>();
            for (var i = 0; i < 3; i++)
                _tweens.MoveTo(NewTarget(), Vector3.one * i, 100f, Ease.OutBack, lockKey: i);
            _tweens.FadeTo(sprite, 0.5f, 100f);
            _tweens.Tick(0.01f);

            Assert.That(() => _tweens.Tick(0.01f), Is.Not.AllocatingGCMemory());
        }
    }
}
