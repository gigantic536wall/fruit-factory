using System.Collections.Generic;
using FruitFactory.Core;
using FruitFactory.Core.Interfaces;
using FruitFactory.Core.Ticking;
using NUnit.Framework;
using UnityEngine;

namespace FruitFactory.Tests.EditMode
{
    public class TickRunnerTests
    {
        private sealed class Probe : ITickable
        {
            private readonly string _name;
            private readonly List<string> _log;

            public Probe(string name, List<string> log)
            {
                _name = name;
                _log = log;
            }

            public float LastDelta { get; private set; }
            public System.Action OnTick { get; set; }

            public void Tick(float deltaTime)
            {
                LastDelta = deltaTime;
                _log.Add(_name);
                OnTick?.Invoke();
            }
        }

        private GameObject _go;
        private TickRunner _runner;
        private PauseService _pause;
        private List<string> _log;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("TickRunnerTest");
            _runner = _go.AddComponent<TickRunner>();
            _pause = new PauseService();
            _runner.Init(_pause);
            _log = new List<string>();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_go);

        [Test]
        public void Phases_RunInOrder_RegardlessOfRegistrationOrder()
        {
            _runner.Register(new Probe("view", _log), TickPhase.View);
            _runner.Register(new Probe("tween", _log), TickPhase.Tween);
            _runner.Register(new Probe("logic", _log), TickPhase.Logic);
            _runner.Register(new Probe("input", _log), TickPhase.Input);

            _runner.RunFrame(0.016f);

            CollectionAssert.AreEqual(new[] { "input", "logic", "tween", "view" }, _log);
        }

        [Test]
        public void DoesNotTick_WhilePaused()
        {
            _runner.Register(new Probe("a", _log), TickPhase.Logic);

            _pause.Pause(PauseReason.Menu);
            _runner.RunFrame(0.016f);
            Assert.IsEmpty(_log);

            _pause.Resume(PauseReason.Menu);
            _runner.RunFrame(0.016f);
            CollectionAssert.AreEqual(new[] { "a" }, _log);
        }

        [Test]
        public void DoesNotTick_BeforeInit()
        {
            var go = new GameObject("NoInit");
            try
            {
                var runner = go.AddComponent<TickRunner>();
                runner.Register(new Probe("a", _log), TickPhase.Logic);
                runner.RunFrame(0.016f);
                Assert.IsEmpty(_log);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void DeltaTime_IsClamped()
        {
            var probe = new Probe("a", _log);
            _runner.Register(probe, TickPhase.Logic);

            _runner.RunFrame(5f);

            Assert.AreEqual(0.1f, probe.LastDelta, 1e-6f);
        }

        [Test]
        public void Unregister_DuringTick_IsSafe_AndTakesEffectNextFrame()
        {
            var b = new Probe("b", _log);
            var a = new Probe("a", _log) { OnTick = () => _runner.Unregister(b) };
            _runner.Register(a, TickPhase.Logic);
            _runner.Register(b, TickPhase.Logic);

            _runner.RunFrame(0.016f);
            _runner.RunFrame(0.016f);

            CollectionAssert.AreEqual(new[] { "a", "a" }, _log);
        }

        [Test]
        public void Register_Twice_TicksOnce()
        {
            var a = new Probe("a", _log);
            _runner.Register(a, TickPhase.Logic);
            _runner.Register(a, TickPhase.Logic);

            _runner.RunFrame(0.016f);

            CollectionAssert.AreEqual(new[] { "a" }, _log);
        }
    }
}
