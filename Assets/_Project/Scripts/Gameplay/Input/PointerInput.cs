using System;
using FruitFactory.Core.Interfaces;
using UnityEngine;

namespace FruitFactory.Gameplay.Input
{
    /// <summary>
    /// Сводит палец и мышь к одному указателю. Тикает в фазе Input у TickRunner, поэтому на паузе молчит.
    /// Жест ведёт первый опустившийся палец; остальные пальцы игнорируются, даже когда первый поднят,
    /// пока все не отпустят экран.
    /// </summary>
    public sealed class PointerInput : IPointerInput, ITickable
    {
        private enum Mode
        {
            None,
            Mouse,
            Touch,
        }

        private readonly IPointerSource _source;
        private Mode _mode;
        private int _fingerId;
        private bool _waitForRelease;

        public PointerInput(IPointerSource source)
        {
            _source = source ?? throw new ArgumentNullException(nameof(source));
        }

        public event Action<Vector2> Pressed;
        public event Action<Vector2> Moved;
        public event Action<Vector2> Released;
        public event Action Canceled;

        public bool IsPressed => _mode != Mode.None;

        public Vector2 Position { get; private set; }

        public void Cancel()
        {
            if (_mode == Mode.None)
                return;

            _mode = Mode.None;
            _waitForRelease = true;
            Canceled?.Invoke();
        }

        public void Tick(float deltaTime)
        {
            var touchCount = _source.TouchCount;

            if (_waitForRelease)
            {
                if (touchCount > 0 || _source.MouseHeld)
                    return;
                _waitForRelease = false;
            }

            switch (_mode)
            {
                case Mode.Touch:
                    TrackTouch(touchCount);
                    break;
                case Mode.Mouse:
                    TrackMouse();
                    break;
                default:
                    TryBegin(touchCount);
                    break;
            }
        }

        private void TryBegin(int touchCount)
        {
            if (touchCount > 0)
            {
                for (var i = 0; i < touchCount; i++)
                {
                    var touch = _source.GetTouch(i);
                    if (touch.phase != TouchPhase.Began)
                        continue;

                    _mode = Mode.Touch;
                    _fingerId = touch.fingerId;
                    Begin(touch.position);
                    return;
                }

                // Пальцы на экране, но новых нет: ждём, пока все отпустят.
                _waitForRelease = true;
                return;
            }

            var held = _source.MouseHeld;
            if (!held && !_source.MouseDownThisFrame)
                return;

            _mode = Mode.Mouse;
            Begin(_source.MousePosition);
            // Клик короче кадра: нажали и отпустили между двумя Tick — завершаем жест сразу.
            if (!held)
                End(_source.MousePosition, false);
        }

        private void TrackTouch(int touchCount)
        {
            for (var i = 0; i < touchCount; i++)
            {
                var touch = _source.GetTouch(i);
                if (touch.fingerId != _fingerId)
                    continue;

                switch (touch.phase)
                {
                    case TouchPhase.Canceled:
                        Cancel();
                        return;
                    case TouchPhase.Ended:
                        End(touch.position, OtherFingersDown(touchCount));
                        return;
                    default:
                        Move(touch.position);
                        return;
                }
            }

            // Палец пропал без Ended (потеря фокуса и т. п.): завершаем в последней точке.
            End(Position, OtherFingersDown(touchCount));
        }

        private bool OtherFingersDown(int touchCount)
        {
            for (var i = 0; i < touchCount; i++)
            {
                var touch = _source.GetTouch(i);
                if (touch.fingerId != _fingerId && touch.phase != TouchPhase.Ended && touch.phase != TouchPhase.Canceled)
                    return true;
            }

            return false;
        }

        private void TrackMouse()
        {
            if (_source.MouseHeld)
                Move(_source.MousePosition);
            else
                End(_source.MousePosition, false);
        }

        private void Begin(Vector2 position)
        {
            Position = position;
            Pressed?.Invoke(position);
        }

        private void Move(Vector2 position)
        {
            if (position == Position)
                return;
            Position = position;
            Moved?.Invoke(position);
        }

        private void End(Vector2 position, bool otherFingersDown)
        {
            _mode = Mode.None;
            Position = position;
            _waitForRelease = otherFingersDown; // оставшиеся пальцы не подхватываем
            Released?.Invoke(position);
        }
    }
}
