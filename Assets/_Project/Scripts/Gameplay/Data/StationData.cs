using System;
using UnityEngine;

namespace FruitFactory.Gameplay.Data
{
    /// <summary>Цех фабрики: 4 спрайта (закрыт, ур. 1–3) и эффекты каждого из 3 уровней.</summary>
    [CreateAssetMenu(menuName = "FruitFactory/Station", fileName = "Station_")]
    public sealed class StationData : ScriptableObject
    {
        [Serializable]
        public sealed class Effect
        {
            public StationEffectKind kind;
            public float value;
        }

        [Serializable]
        public sealed class Tier
        {
            [Tooltip("Эффекты этого уровня цеха — абсолютные значения.")]
            public Effect[] effects = new Effect[0];
        }

        [Tooltip("Неизменный после релиза id.")]
        public string id;
        public string nameKey;
        [Tooltip("0 — закрыт, 1–3 — уровни.")]
        public Sprite[] sprites = new Sprite[4];
        [Tooltip("Уровни 1–3.")]
        public Tier[] tiers = new Tier[3];

        public int MaxLevel => tiers.Length;
    }
}
