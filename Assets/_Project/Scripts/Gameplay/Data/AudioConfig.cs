using UnityEngine;

namespace FruitFactory.Gameplay.Data
{
    /// <summary>Звуки и громкости (раздел 15: музыка ≤ 1,5 МБ моно, SFX ≤ 40 КБ, всего ≤ 3 МБ).</summary>
    [CreateAssetMenu(menuName = "FruitFactory/Audio Config", fileName = "AudioConfig")]
    public sealed class AudioConfig : ScriptableObject
    {
        public AudioClip music;
        [Range(0f, 1f)] public float musicVolume = 0.35f;
        [Range(0f, 1f)] public float sfxVolume = 0.8f;
        [Tooltip("Одновременно звучащих эффектов.")]
        [Min(1)] public int sfxVoices = 8;
        [Tooltip("Слияние звучит на столько полутонов выше с каждой ступенью фрукта.")]
        [Min(0f)] public float mergeSemitonesPerLevel = 1f;

        public AudioClip crate;
        public AudioClip spawn;
        public AudioClip merge;
        public AudioClip topMerge;
        public AudioClip deliver;
        public AudioClip coin;
        public AudioClip win;
        public AudioClip lose;
        public AudioClip click;
        public AudioClip upgrade;
        public AudioClip newFruit;
        public AudioClip deny;
    }
}
