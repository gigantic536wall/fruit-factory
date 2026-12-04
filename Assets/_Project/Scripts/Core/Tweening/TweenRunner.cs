using System;
using FruitFactory.Core.Interfaces;
using UnityEngine;

namespace FruitFactory.Core.Tweening
{
    /// <summary>
    /// Свои твины без сторонних пакетов: локальная позиция, локальный масштаб, прозрачность спрайта.
    /// Хранит твины в массиве структур, в Tick не выделяет память. Тикает в фазе Tween у TickRunner,
    /// поэтому на паузе замирает и продолжает с того же места.
    /// Ключ блокировки (обычно индекс клетки) занят, пока на нём идёт хотя бы один твин.
    /// </summary>
    public sealed class TweenRunner : ITickable
    {
        public const int NoLock = -1;

        private enum Kind : byte
        {
            Move = 0,
            Scale = 1,
            Fade = 2,
        }

        private struct Tween
        {
            public int Id;
            public Kind Kind;
            public Transform Transform;
            public SpriteRenderer Renderer;
            public Vector3 From;
            public Vector3 To;
            public float Duration;
            public float Elapsed;
            public Ease Ease;
            public int LockKey;
            public Action OnComplete;
            public bool Alive;
        }

        private Tween[] _tweens;
        private int _count;
        private int _nextId = 1;
        private bool _ticking;

        public TweenRunner(int capacity = 32)
        {
            _tweens = new Tween[Mathf.Max(1, capacity)];
        }

        /// <summary>Сколько твинов сейчас идёт.</summary>
        public int ActiveCount
        {
            get
            {
                var active = 0;
                for (var i = 0; i < _count; i++)
                    if (_tweens[i].Alive)
                        active++;
                return active;
            }
        }

        public int MoveTo(Transform target, Vector3 to, float duration, Ease ease = Ease.OutQuad,
            int lockKey = NoLock, Action onComplete = null) =>
            Start(Kind.Move, target, null, target != null ? target.localPosition : default, to, duration, ease, lockKey, onComplete);

        public int ScaleTo(Transform target, Vector3 to, float duration, Ease ease = Ease.OutQuad,
            int lockKey = NoLock, Action onComplete = null) =>
            Start(Kind.Scale, target, null, target != null ? target.localScale : default, to, duration, ease, lockKey, onComplete);

        public int FadeTo(SpriteRenderer target, float alpha, float duration, Ease ease = Ease.OutQuad,
            int lockKey = NoLock, Action onComplete = null) =>
            Start(Kind.Fade, target != null ? target.transform : null, target,
                new Vector3(target != null ? target.color.a : 0f, 0f, 0f), new Vector3(alpha, 0f, 0f),
                duration, ease, lockKey, onComplete);

        /// <summary>Остановить твин; complete = true ставит конечное значение и вызывает OnComplete.</summary>
        public void Kill(int id, bool complete = false)
        {
            for (var i = 0; i < _count; i++)
            {
                if (_tweens[i].Alive && _tweens[i].Id == id)
                {
                    Finish(i, complete);
                    return;
                }
            }
        }

        /// <summary>Остановить все твины объекта, например перед возвратом в пул.</summary>
        public void KillTarget(Transform target, bool complete = false)
        {
            for (var i = 0; i < _count; i++)
                if (_tweens[i].Alive && _tweens[i].Transform == target)
                    Finish(i, complete);
        }

        public bool IsLocked(int lockKey)
        {
            if (lockKey == NoLock)
                return false;

            for (var i = 0; i < _count; i++)
                if (_tweens[i].Alive && _tweens[i].LockKey == lockKey)
                    return true;
            return false;
        }

        public void Tick(float deltaTime)
        {
            // Твины, запущенные из OnComplete, начинают со следующего кадра.
            _ticking = true;
            try
            {
                var count = _count;
                for (var i = 0; i < count; i++)
                    Step(i, deltaTime);
            }
            finally
            {
                _ticking = false;
                Compact();
            }
        }

        private void Step(int index, float deltaTime)
        {
            ref var tween = ref _tweens[index];
            if (!tween.Alive)
                return;

            if (tween.Transform == null)
            {
                // Объект уничтожен: твин молча снимается, коллбэк не вызывается.
                tween.Alive = false;
                tween.OnComplete = null;
                return;
            }

            tween.Elapsed += deltaTime;
            if (tween.Elapsed >= tween.Duration)
            {
                Finish(index, true);
                return;
            }

            Apply(ref tween, Easing.Evaluate(tween.Ease, tween.Elapsed / tween.Duration));
        }

        private int Start(Kind kind, Transform target, SpriteRenderer renderer, Vector3 from, Vector3 to,
            float duration, Ease ease, int lockKey, Action onComplete)
        {
            if (target == null)
                return 0;

            // Новый твин того же вида на том же объекте заменяет старый, чтобы они не спорили.
            for (var i = 0; i < _count; i++)
                if (_tweens[i].Alive && _tweens[i].Kind == kind && _tweens[i].Transform == target)
                    Finish(i, false);

            // Сначала пробуем освободить места убитых твинов; посреди Tick сдвигать массив нельзя.
            if (_count == _tweens.Length && !_ticking)
                Compact();
            if (_count == _tweens.Length)
                Array.Resize(ref _tweens, _tweens.Length * 2);

            var id = _nextId++;
            _tweens[_count++] = new Tween
            {
                Id = id,
                Kind = kind,
                Transform = target,
                Renderer = renderer,
                From = from,
                To = to,
                Duration = Mathf.Max(duration, 0.0001f),
                Ease = ease,
                LockKey = lockKey,
                OnComplete = onComplete,
                Alive = true,
            };
            return id;
        }

        private void Finish(int index, bool complete)
        {
            ref var tween = ref _tweens[index];
            tween.Alive = false;
            var callback = tween.OnComplete;
            tween.OnComplete = null;

            if (!complete || tween.Transform == null)
                return;

            Apply(ref tween, 1f);
            callback?.Invoke();
        }

        private static void Apply(ref Tween tween, float k)
        {
            switch (tween.Kind)
            {
                case Kind.Move:
                    tween.Transform.localPosition = Vector3.LerpUnclamped(tween.From, tween.To, k);
                    break;
                case Kind.Scale:
                    tween.Transform.localScale = Vector3.LerpUnclamped(tween.From, tween.To, k);
                    break;
                case Kind.Fade:
                    if (tween.Renderer == null)
                        return;
                    var color = tween.Renderer.color;
                    color.a = Mathf.LerpUnclamped(tween.From.x, tween.To.x, k);
                    tween.Renderer.color = color;
                    break;
            }
        }

        private void Compact()
        {
            var write = 0;
            for (var read = 0; read < _count; read++)
            {
                if (!_tweens[read].Alive)
                    continue;
                if (write != read)
                    _tweens[write] = _tweens[read];
                write++;
            }

            for (var i = write; i < _count; i++)
                _tweens[i] = default;
            _count = write;
        }
    }
}
