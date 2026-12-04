using FruitFactory.Core.Interfaces;
using FruitFactory.Core.Logging;
using UnityEngine;

namespace FruitFactory.Gameplay.Quality
{
    /// <summary>
    /// Качество по устройству (раздел 15): телефон и планшет — уровень Mobile (URP-Low, render scale 0,85),
    /// ПК — PC (URP-High). Если на PC средний FPS два окна подряд ниже порога — один раз понижает до Mobile.
    /// </summary>
    public sealed class QualityService : ITickable
    {
        public const string MobileLevel = "Mobile";
        public const string DesktopLevel = "PC";
        public const float WindowSec = 5f;
        public const float MinFps = 40f;
        public const int SlowWindowsToDowngrade = 2;

        private float _windowTime;
        private int _windowFrames;
        private int _slowWindows;

        public QualityService(bool isMobile)
        {
            Apply(isMobile ? MobileLevel : DesktopLevel);
        }

        public string Current { get; private set; }

        /// <summary>Понижение уже было — дальше не следим.</summary>
        public bool Downgraded { get; private set; }

        public void Tick(float deltaTime)
        {
            if (Downgraded || Current != DesktopLevel)
                return;

            _windowTime += deltaTime;
            _windowFrames++;
            if (_windowTime < WindowSec)
                return;

            var fps = _windowFrames / _windowTime;
            _windowTime = 0f;
            _windowFrames = 0;
            _slowWindows = fps < MinFps ? _slowWindows + 1 : 0;
            if (_slowWindows < SlowWindowsToDowngrade)
                return;

            GameLog.Warning(nameof(QualityService), $"FPS {fps:0} ниже {MinFps:0} — качество понижено до {MobileLevel}.");
            Apply(MobileLevel);
            Downgraded = true;
        }

        private void Apply(string level)
        {
            Current = level;
            var names = QualitySettings.names;
            for (var i = 0; i < names.Length; i++)
            {
                if (names[i] != level)
                    continue;
                QualitySettings.SetQualityLevel(i, true);
                return;
            }

            GameLog.Warning(nameof(QualityService), $"Нет уровня качества «{level}».");
        }
    }
}
