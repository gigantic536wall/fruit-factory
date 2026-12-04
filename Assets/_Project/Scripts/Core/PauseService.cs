using System;

namespace FruitFactory.Core
{
    /// <summary>Причины паузы; игра стоит, пока выставлена хотя бы одна.</summary>
    [Flags]
    public enum PauseReason
    {
        None = 0,
        Ad = 1 << 0,
        TabHidden = 1 << 1,
        Menu = 1 << 2,
        Platform = 1 << 3,
    }

    /// <summary>
    /// Пауза с причинами: реклама, скрытая вкладка, меню, платформа.
    /// PausedChanged срабатывает только при переходе «идёт ↔ стоит».
    /// </summary>
    public sealed class PauseService
    {
        public event Action<bool> PausedChanged;

        public PauseReason Reasons { get; private set; }

        public bool IsPaused => Reasons != PauseReason.None;

        public void Pause(PauseReason reason) => Set(reason, true);

        public void Resume(PauseReason reason) => Set(reason, false);

        public void Set(PauseReason reason, bool paused)
        {
            if (reason == PauseReason.None)
                return;

            var wasPaused = IsPaused;
            Reasons = paused ? Reasons | reason : Reasons & ~reason;

            if (wasPaused != IsPaused)
                PausedChanged?.Invoke(IsPaused);
        }
    }
}
