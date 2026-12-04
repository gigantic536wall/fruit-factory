using System.Collections.Generic;
using FruitFactory.Core.Interfaces;
using FruitFactory.Core.Logging;
using UnityEngine;

namespace FruitFactory.Core.Ticking
{
    /// <summary>Порядок обработки внутри кадра.</summary>
    public enum TickPhase
    {
        Input = 0,
        Logic = 1,
        Tween = 2,
        View = 3,
    }

    /// <summary>
    /// Единственный Update() в игре: ввод → логика → твины → вид.
    /// Не тикает на паузе и до Init. Подписки, добавленные во время кадра, начинают тикать со следующего.
    /// </summary>
    public sealed class TickRunner : MonoBehaviour
    {
        // Защита от скачка после долгого кадра (вкладка свёрнута, GC, загрузка).
        private const float MaxDeltaTime = 0.1f;
        private const int PhaseCount = 4;

        private readonly List<ITickable>[] _phases =
        {
            new List<ITickable>(8), new List<ITickable>(16), new List<ITickable>(4), new List<ITickable>(16),
        };

        private PauseService _pause;
        private bool _hasRemovals;

        public bool IsRunning => _pause != null && !_pause.IsPaused;

        public void Init(PauseService pause)
        {
            if (pause == null)
            {
                GameLog.Error(nameof(TickRunner), "Init: PauseService не передан.");
                return;
            }

            _pause = pause;
        }

        public void Register(ITickable tickable, TickPhase phase)
        {
            var list = _phases[(int)phase];
            if (tickable != null && !list.Contains(tickable))
                list.Add(tickable);
        }

        public void Unregister(ITickable tickable)
        {
            for (var p = 0; p < PhaseCount; p++)
            {
                var list = _phases[p];
                var index = list.IndexOf(tickable);
                if (index < 0)
                    continue;

                // Не сдвигаем список посреди обхода: место чистится после кадра.
                list[index] = null;
                _hasRemovals = true;
            }
        }

        /// <summary>Один кадр; Update() вызывает его с Time.deltaTime, тесты — напрямую.</summary>
        public void RunFrame(float deltaTime)
        {
            if (!IsRunning)
                return;

            var dt = Mathf.Min(deltaTime, MaxDeltaTime);
            for (var p = 0; p < PhaseCount; p++)
            {
                var list = _phases[p];
                var count = list.Count;
                for (var i = 0; i < count; i++)
                    list[i]?.Tick(dt);
            }

            if (_hasRemovals)
                Compact();
        }

        private void Update() => RunFrame(Time.deltaTime);

        private void Compact()
        {
            for (var p = 0; p < PhaseCount; p++)
                _phases[p].RemoveAll(t => t == null);
            _hasRemovals = false;
        }
    }
}
