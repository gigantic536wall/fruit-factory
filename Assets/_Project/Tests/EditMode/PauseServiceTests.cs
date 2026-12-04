using System.Collections.Generic;
using FruitFactory.Core;
using NUnit.Framework;

namespace FruitFactory.Tests.EditMode
{
    public class PauseServiceTests
    {
        private PauseService _pause;
        private List<bool> _events;

        [SetUp]
        public void SetUp()
        {
            _pause = new PauseService();
            _events = new List<bool>();
            _pause.PausedChanged += _events.Add;
        }

        [Test]
        public void StartsUnpaused()
        {
            Assert.IsFalse(_pause.IsPaused);
            Assert.AreEqual(PauseReason.None, _pause.Reasons);
        }

        [Test]
        public void Pause_SetsReasonAndRaisesEventOnce()
        {
            _pause.Pause(PauseReason.Ad);
            _pause.Pause(PauseReason.Ad);

            Assert.IsTrue(_pause.IsPaused);
            Assert.AreEqual(PauseReason.Ad, _pause.Reasons);
            CollectionAssert.AreEqual(new[] { true }, _events);
        }

        [Test]
        public void StaysPaused_WhileAnyReasonRemains()
        {
            _pause.Pause(PauseReason.Ad);
            _pause.Pause(PauseReason.TabHidden);
            _pause.Resume(PauseReason.Ad);

            Assert.IsTrue(_pause.IsPaused);
            Assert.AreEqual(PauseReason.TabHidden, _pause.Reasons);
            CollectionAssert.AreEqual(new[] { true }, _events);

            _pause.Resume(PauseReason.TabHidden);

            Assert.IsFalse(_pause.IsPaused);
            CollectionAssert.AreEqual(new[] { true, false }, _events);
        }

        [Test]
        public void Resume_ReasonNotSet_DoesNothing()
        {
            _pause.Pause(PauseReason.Menu);
            _pause.Resume(PauseReason.Platform);

            Assert.AreEqual(PauseReason.Menu, _pause.Reasons);
            CollectionAssert.AreEqual(new[] { true }, _events);
        }

        [Test]
        public void None_IsIgnored()
        {
            _pause.Pause(PauseReason.None);

            Assert.IsFalse(_pause.IsPaused);
            Assert.IsEmpty(_events);
        }

        [Test]
        public void CombinedFlags_PauseAndResumeTogether()
        {
            _pause.Pause(PauseReason.Ad | PauseReason.Menu);
            _pause.Resume(PauseReason.Ad | PauseReason.Menu);

            Assert.IsFalse(_pause.IsPaused);
            CollectionAssert.AreEqual(new[] { true, false }, _events);
        }
    }
}
