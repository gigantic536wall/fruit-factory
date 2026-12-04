using FruitFactory.Gameplay.Audio;
using FruitFactory.Gameplay.Data;
using FruitFactory.Gameplay.Quality;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace FruitFactory.Tests.EditMode
{
    /// <summary>Качество по устройству и FPS; звук слияния выше с каждой ступенью; бюджет звука раздела 15.</summary>
    public class QualityAudioTests
    {
        private int _quality;

        [SetUp]
        public void SetUp() => _quality = QualitySettings.GetQualityLevel();

        [TearDown]
        public void TearDown() => QualitySettings.SetQualityLevel(_quality, false);

        [Test]
        public void Quality_ByDevice_AndDowngradeAfterTwoSlowWindows()
        {
            Assert.AreEqual(QualityService.MobileLevel, new QualityService(true).Current);

            var service = new QualityService(false);
            Assert.AreEqual(QualityService.DesktopLevel, service.Current);
            Assert.AreEqual(QualityService.DesktopLevel, QualitySettings.names[QualitySettings.GetQualityLevel()]);

            Run(service, 30f, QualityService.WindowSec);
            Assert.IsFalse(service.Downgraded, "одно медленное окно — ещё не повод");
            Run(service, 60f, QualityService.WindowSec);
            Run(service, 30f, QualityService.WindowSec);
            Assert.IsFalse(service.Downgraded, "медленные окна не подряд");
            Run(service, 30f, QualityService.WindowSec);

            Assert.IsTrue(service.Downgraded);
            Assert.AreEqual(QualityService.MobileLevel, QualitySettings.names[QualitySettings.GetQualityLevel()]);
        }

        [Test]
        public void MergePitch_RisesBySemitonePerLevel()
        {
            var config = ScriptableObject.CreateInstance<AudioConfig>();
            var root = new GameObject("AudioTest");
            try
            {
                var audio = new AudioManager(config, root.transform);

                Assert.AreEqual(1f, audio.MergePitch(2), 1e-5f);
                Assert.AreEqual(Mathf.Pow(2f, 1f / 12f), audio.MergePitch(3), 1e-5f);
                Assert.AreEqual(2f, audio.MergePitch(14), 1e-4f);
                Assert.AreEqual(config.sfxVoices + 1, root.GetComponentsInChildren<AudioSource>().Length);
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void AudioConfig_AllClipsSet_AndWithinBudget()
        {
            var config = AssetDatabase.LoadAssetAtPath<AudioConfig>("Assets/_Project/Data/Config/AudioConfig.asset");
            var clips = new[]
            {
                config.crate, config.spawn, config.merge, config.topMerge, config.deliver, config.coin, config.win,
                config.lose, config.click, config.upgrade, config.newFruit, config.deny,
            };

            Assert.IsNotNull(config.music);
            Assert.AreEqual(1, config.music.channels, "музыка моно");
            foreach (var clip in clips)
            {
                Assert.IsNotNull(clip);
                Assert.AreEqual(1, clip.channels, clip.name);
                Assert.LessOrEqual(clip.length, 2f, clip.name);
            }
        }

        private static void Run(QualityService service, float fps, float seconds)
        {
            var frames = Mathf.CeilToInt(fps * seconds) + 1; // +1 кадр: окно закрывается, несмотря на ошибку float
            for (var i = 0; i < frames; i++)
                service.Tick(1f / fps);
        }
    }
}
