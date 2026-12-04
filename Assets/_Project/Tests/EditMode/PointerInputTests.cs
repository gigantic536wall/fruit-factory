using System.Collections.Generic;
using FruitFactory.Gameplay.Input;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools.Constraints;

namespace FruitFactory.Tests.EditMode
{
    public class PointerInputTests
    {
        private sealed class FakeSource : IPointerSource
        {
            public readonly List<Touch> Touches = new List<Touch>();

            public int TouchCount => Touches.Count;
            public Touch GetTouch(int index) => Touches[index];
            public bool MouseHeld { get; set; }
            public bool MouseDownThisFrame { get; set; }
            public Vector2 MousePosition { get; set; }

            public void SetTouches(params Touch[] touches)
            {
                Touches.Clear();
                Touches.AddRange(touches);
            }
        }

        private static Touch T(int finger, TouchPhase phase, float x, float y) =>
            new Touch { fingerId = finger, phase = phase, position = new Vector2(x, y) };

        private FakeSource _source;
        private PointerInput _input;
        private List<string> _log;

        [SetUp]
        public void SetUp()
        {
            _source = new FakeSource();
            _input = new PointerInput(_source);
            _log = new List<string>();
            _input.Pressed += p => _log.Add($"down {p.x:0} {p.y:0}");
            _input.Moved += p => _log.Add($"move {p.x:0} {p.y:0}");
            _input.Released += p => _log.Add($"up {p.x:0} {p.y:0}");
            _input.Canceled += () => _log.Add("cancel");
        }

        private void Frame() => _input.Tick(0.016f);

        [Test]
        public void Mouse_PressDragRelease()
        {
            _source.MouseHeld = true;
            _source.MousePosition = new Vector2(10, 20);
            Frame();
            Assert.IsTrue(_input.IsPressed);

            Frame(); // мышь стоит — Moved нет
            _source.MousePosition = new Vector2(15, 25);
            Frame();
            _source.MouseHeld = false;
            Frame();

            CollectionAssert.AreEqual(new[] { "down 10 20", "move 15 25", "up 15 25" }, _log);
            Assert.IsFalse(_input.IsPressed);
        }

        [Test]
        public void Touch_BeginMoveEnd()
        {
            _source.SetTouches(T(3, TouchPhase.Began, 100, 200));
            Frame();
            _source.SetTouches(T(3, TouchPhase.Moved, 110, 205));
            Frame();
            _source.SetTouches(T(3, TouchPhase.Stationary, 110, 205));
            Frame();
            _source.SetTouches(T(3, TouchPhase.Ended, 112, 206));
            Frame();
            _source.SetTouches();
            Frame();

            CollectionAssert.AreEqual(new[] { "down 100 200", "move 110 205", "up 112 206" }, _log);
        }

        [Test]
        public void SecondFinger_IsIgnored()
        {
            _source.SetTouches(T(0, TouchPhase.Began, 10, 10));
            Frame();
            _source.SetTouches(T(0, TouchPhase.Moved, 20, 10), T(1, TouchPhase.Began, 500, 500));
            Frame();
            _source.SetTouches(T(0, TouchPhase.Stationary, 20, 10), T(1, TouchPhase.Moved, 600, 600));
            Frame();
            _source.SetTouches(T(0, TouchPhase.Ended, 20, 10), T(1, TouchPhase.Moved, 650, 650));
            Frame();

            // Первый палец поднят, второй ещё на экране и двигается — его не подхватываем.
            _source.SetTouches(T(1, TouchPhase.Moved, 700, 700));
            Frame();
            _source.SetTouches(T(1, TouchPhase.Ended, 700, 700));
            Frame();
            _source.SetTouches();
            Frame();

            CollectionAssert.AreEqual(new[] { "down 10 10", "move 20 10", "up 20 10" }, _log);

            // После того как все отпустили, новое касание снова работает.
            _source.SetTouches(T(2, TouchPhase.Began, 30, 30));
            Frame();
            Assert.AreEqual("down 30 30", _log[_log.Count - 1]);
        }

        [Test]
        public void QuickRetap_NextFrame_IsAccepted()
        {
            _source.SetTouches(T(0, TouchPhase.Began, 10, 10));
            Frame();
            _source.SetTouches(T(0, TouchPhase.Ended, 10, 10));
            Frame();
            _source.SetTouches(T(1, TouchPhase.Began, 40, 40));
            Frame();

            CollectionAssert.AreEqual(new[] { "down 10 10", "up 10 10", "down 40 40" }, _log);
        }

        [Test]
        public void Cancel_RaisesCanceled_AndWaitsForRelease()
        {
            _source.MouseHeld = true;
            _source.MousePosition = new Vector2(5, 5);
            Frame();

            _input.Cancel();
            _source.MousePosition = new Vector2(50, 50);
            Frame();
            Frame();
            _source.MouseHeld = false;
            Frame();
            _source.MouseHeld = true;
            Frame();

            CollectionAssert.AreEqual(new[] { "down 5 5", "cancel", "down 50 50" }, _log);
        }

        [Test]
        public void Cancel_WhenIdle_DoesNothing()
        {
            _input.Cancel();
            _source.MouseHeld = true;
            Frame();

            CollectionAssert.AreEqual(new[] { "down 0 0" }, _log);
        }

        [Test]
        public void SystemCanceledTouch_RaisesCanceled()
        {
            _source.SetTouches(T(0, TouchPhase.Began, 10, 10));
            Frame();
            _source.SetTouches(T(0, TouchPhase.Canceled, 10, 10));
            Frame();

            CollectionAssert.AreEqual(new[] { "down 10 10", "cancel" }, _log);
        }

        [Test]
        public void FingerAlreadyDown_WithoutBegan_IsIgnoredUntilLifted()
        {
            // Например, касание началось на паузе, когда ввод не тикал.
            _source.SetTouches(T(0, TouchPhase.Moved, 10, 10));
            Frame();
            _source.SetTouches();
            Frame();
            _source.SetTouches(T(1, TouchPhase.Began, 20, 20));
            Frame();

            CollectionAssert.AreEqual(new[] { "down 20 20" }, _log);
        }

        [Test]
        public void ClickShorterThanFrame_IsPressAndRelease()
        {
            _source.MouseDownThisFrame = true;
            _source.MouseHeld = false;
            _source.MousePosition = new Vector2(7, 8);
            Frame();
            _source.MouseDownThisFrame = false;
            Frame();

            CollectionAssert.AreEqual(new[] { "down 7 8", "up 7 8" }, _log);
            Assert.IsFalse(_input.IsPressed);
        }

        [Test]
        public void Tick_DoesNotAllocate()
        {
            var input = new PointerInput(_source);
            var sum = 0f;
            input.Moved += p => sum += p.x;
            _source.SetTouches(T(0, TouchPhase.Began, 10, 10));
            input.Tick(0.016f);

            _source.SetTouches(T(0, TouchPhase.Moved, 20, 10));
            NUnit.Framework.Assert.That(() => input.Tick(0.016f),
                UnityEngine.TestTools.Constraints.Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void TrackedFingerVanishes_ReleasesAtLastPosition()
        {
            _source.SetTouches(T(0, TouchPhase.Began, 10, 10));
            Frame();
            _source.SetTouches(T(0, TouchPhase.Moved, 30, 10));
            Frame();
            _source.SetTouches();
            Frame();

            CollectionAssert.AreEqual(new[] { "down 10 10", "move 30 10", "up 30 10" }, _log);
        }
    }
}
