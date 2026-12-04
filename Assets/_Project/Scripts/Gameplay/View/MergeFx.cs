using FruitFactory.Core.Interfaces;
using FruitFactory.Core.Random;
using UnityEngine;

namespace FruitFactory.Gameplay.View
{
    /// <summary>
    /// Сочность слияния: вспышка и 6–10 капель цвета фрукта разлетаются и падают. Спрайты создаются один раз
    /// (пул фиксированного размера), кадр не аллоцирует; случайность — только SeededRandom.
    /// </summary>
    public sealed class MergeFx : ITickable
    {
        private const string SortingLayer = "FX";
        private const int MinDrops = 6;
        private const int MaxDrops = 10;
        private const float FlashSec = 0.22f;
        private const float FlashFrom = 0.5f;
        private const float FlashTo = 1.5f;
        private const float FlashAlpha = 0.75f;
        private const float DropSpeedMin = 2.4f;
        private const float DropSpeedMax = 4.4f;
        private const float DropSizeMin = 0.1f;
        private const float DropSizeMax = 0.19f;
        private const float DropLifeMin = 0.35f;
        private const float DropLifeMax = 0.55f;
        private const float Gravity = -11f;
        private const float FadeShare = 0.4f;

        private readonly Particle[] _drops;
        private readonly Particle[] _flashes;
        private readonly SeededRandom _rng;

        private struct Particle
        {
            public Transform Transform;
            public SpriteRenderer Renderer;
            public Vector2 Velocity;
            public Color Color;
            public float Age;
            public float Life;
            public bool Alive;
        }

        public MergeFx(Transform parent, Sprite sprite, int dropCapacity, int flashCapacity, ulong seed)
        {
            _rng = new SeededRandom(seed);
            var root = new GameObject("MergeFx").transform;
            root.SetParent(parent, false);
            _drops = Create(root, sprite, dropCapacity, "Drop", 40);
            _flashes = Create(root, sprite, flashCapacity, "Flash", 39);
        }

        /// <summary>Сколько частиц сейчас летит (для тестов).</summary>
        public int AliveCount
        {
            get
            {
                var count = 0;
                foreach (var p in _drops)
                    if (p.Alive)
                        count++;
                foreach (var p in _flashes)
                    if (p.Alive)
                        count++;
                return count;
            }
        }

        public void Play(Vector2 position, Color color)
        {
            var flash = Free(_flashes);
            if (flash >= 0)
                Launch(ref _flashes[flash], position, Vector2.zero, Color.Lerp(color, Color.white, 0.6f), FlashSec, FlashFrom);

            var count = _rng.Range(MinDrops, MaxDrops + 1);
            for (var i = 0; i < count; i++)
            {
                var index = Free(_drops);
                if (index < 0)
                    return;
                var angle = _rng.NextFloat() * Mathf.PI * 2f;
                var speed = Mathf.Lerp(DropSpeedMin, DropSpeedMax, _rng.NextFloat());
                var velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * 0.8f + 0.5f) * speed;
                var life = Mathf.Lerp(DropLifeMin, DropLifeMax, _rng.NextFloat());
                var size = Mathf.Lerp(DropSizeMin, DropSizeMax, _rng.NextFloat());
                Launch(ref _drops[index], position, velocity, color, life, size);
            }
        }

        public void Tick(float deltaTime)
        {
            for (var i = 0; i < _flashes.Length; i++)
            {
                ref var p = ref _flashes[i];
                if (!p.Alive)
                    continue;
                p.Age += deltaTime;
                var k = Mathf.Clamp01(p.Age / p.Life);
                p.Transform.localScale = Vector3.one * Mathf.Lerp(FlashFrom, FlashTo, 1f - (1f - k) * (1f - k));
                SetAlpha(ref p, FlashAlpha * (1f - k));
                if (k >= 1f)
                    Stop(ref p);
            }

            for (var i = 0; i < _drops.Length; i++)
            {
                ref var p = ref _drops[i];
                if (!p.Alive)
                    continue;
                p.Age += deltaTime;
                p.Velocity.y += Gravity * deltaTime;
                var position = p.Transform.localPosition;
                position.x += p.Velocity.x * deltaTime;
                position.y += p.Velocity.y * deltaTime;
                p.Transform.localPosition = position;
                var k = p.Age / p.Life;
                var fade = k < 1f - FadeShare ? 1f : Mathf.Clamp01((1f - k) / FadeShare);
                SetAlpha(ref p, fade);
                if (k >= 1f)
                    Stop(ref p);
            }
        }

        private static void Launch(ref Particle p, Vector2 position, Vector2 velocity, Color color, float life, float size)
        {
            p.Transform.localPosition = new Vector3(position.x, position.y, 0f);
            p.Transform.localScale = Vector3.one * size;
            p.Velocity = velocity;
            p.Color = color;
            p.Age = 0f;
            p.Life = life;
            p.Alive = true;
            p.Renderer.color = color;
            p.Renderer.enabled = true;
        }

        private static void Stop(ref Particle p)
        {
            p.Alive = false;
            p.Renderer.enabled = false;
        }

        private static void SetAlpha(ref Particle p, float alpha)
        {
            var color = p.Color;
            color.a *= alpha;
            p.Renderer.color = color;
        }

        private static int Free(Particle[] particles)
        {
            for (var i = 0; i < particles.Length; i++)
                if (!particles[i].Alive)
                    return i;
            return -1;
        }

        private static Particle[] Create(Transform root, Sprite sprite, int capacity, string name, int order)
        {
            var particles = new Particle[capacity];
            for (var i = 0; i < capacity; i++)
            {
                var go = new GameObject(name);
                go.transform.SetParent(root, false);
                var renderer = go.AddComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                renderer.sortingLayerName = SortingLayer;
                renderer.sortingOrder = order;
                renderer.enabled = false;
                particles[i] = new Particle { Transform = go.transform, Renderer = renderer };
            }

            return particles;
        }
    }
}
