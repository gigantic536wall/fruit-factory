using FruitFactory.Gameplay.Board;
using FruitFactory.Gameplay.Collection;
using FruitFactory.Gameplay.Data;
using FruitFactory.Gameplay.Factory;
using FruitFactory.Gameplay.Level;
using FruitFactory.Gameplay.Orders;
using UnityEngine;

namespace FruitFactory.Gameplay.Audio
{
    /// <summary>
    /// Звук игры: пул источников для эффектов (самый старый уступает место), музыка в отдельном источнике.
    /// Слушает события сервисов и поля, ничего в них не меняет. Слияние звучит выше с каждой ступенью фрукта.
    /// Пауза и выключение звука — через AudioListener (GameBootstrap и настройки).
    /// </summary>
    public sealed class AudioManager
    {
        private readonly AudioConfig _config;
        private readonly AudioSource[] _voices;
        private readonly AudioSource _music;
        private int _next;

        public AudioManager(AudioConfig config, Transform parent)
        {
            _config = config;
            var root = new GameObject("Audio");
            root.transform.SetParent(parent, false);
            _voices = new AudioSource[Mathf.Max(1, config.sfxVoices)];
            for (var i = 0; i < _voices.Length; i++)
                _voices[i] = CreateSource(root, false);
            _music = CreateSource(root, true);
        }

        /// <summary>Подписаться на события; музыка начинает играть сразу.</summary>
        public void Watch(BoardModel board, LevelController level, OrderService orders, FactoryService factory,
            CollectionService collection)
        {
            board.Changed += OnBoardChanged;
            level.StateChanged += OnLevelState;
            orders.OrderCompleted += (_, __) => Play(_config.coin);
            factory.Upgraded += (_, __) => Play(_config.upgrade);
            collection.Discovered += (_, __) => Play(_config.newFruit);
            PlayMusic();
        }

        /// <summary>Вибрация телефона на важных событиях (мс); null — без вибрации.</summary>
        public System.Action<int> Vibrate { get; set; }

        /// <summary>Музыка и звуковые эффекты включаются раздельно (настройки).</summary>
        public void ApplySettings(bool music, bool sfx)
        {
            _music.mute = !music;
            foreach (var voice in _voices)
                voice.mute = !sfx;
        }

        public void PlayClick() => Play(_config.click);

        public void PlayDeny() => Play(_config.deny);

        public void Play(AudioClip clip, float pitch = 1f)
        {
            if (clip == null)
                return;
            var source = _voices[_next];
            _next = (_next + 1) % _voices.Length;
            source.Stop();
            source.clip = clip;
            source.pitch = pitch;
            source.volume = _config.sfxVolume;
            source.Play();
        }

        private void PlayMusic()
        {
            if (_config.music == null || _music.isPlaying)
                return;
            _music.clip = _config.music;
            _music.volume = _config.musicVolume;
            _music.Play();
        }

        private void OnBoardChanged(BoardModel board)
        {
            var events = board.Events;
            for (var i = 0; i < events.Count; i++)
            {
                var e = events[i];
                switch (e.Type)
                {
                    case BoardEventType.Spawned:
                        Play(_config.crate);
                        Play(_config.spawn);
                        break;
                    case BoardEventType.Merged:
                        Play(_config.merge, MergePitch(e.Level));
                        Vibrate?.Invoke(15);
                        break;
                    case BoardEventType.TopMerged:
                        Play(_config.topMerge);
                        Vibrate?.Invoke(40);
                        break;
                    case BoardEventType.Eaten:
                        Play(_config.deny);
                        Vibrate?.Invoke(30);
                        break;
                    case BoardEventType.Delivered:
                        Play(_config.deliver);
                        break;
                }
            }
        }

        private void OnLevelState(LevelState state)
        {
            if (state == LevelState.Won)
            {
                Play(_config.win);
                Vibrate?.Invoke(60);
            }
            else if (state == LevelState.OutOfMoves)
                Play(_config.lose);
        }

        /// <summary>Ступень 2 — исходная высота, каждая следующая на mergeSemitonesPerLevel полутонов выше.</summary>
        public float MergePitch(int level) => Mathf.Pow(2f, (level - 2) * _config.mergeSemitonesPerLevel / 12f);

        private static AudioSource CreateSource(GameObject root, bool loop)
        {
            var source = root.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            return source;
        }
    }
}
