using UnityEngine;

namespace FruitFactory.Gameplay.Data
{
    /// <summary>Цепочка слияния: fruits[0] — ступень 1. В MVP одна цепочка из 10 фруктов.</summary>
    [CreateAssetMenu(menuName = "FruitFactory/Chain", fileName = "Chain_")]
    public sealed class ChainData : ScriptableObject
    {
        public string id;
        public FruitData[] fruits = new FruitData[0];

        public int MaxLevel => fruits.Length;

        /// <summary>Фрукт ступени level (1…MaxLevel) или null.</summary>
        public FruitData Get(int level) =>
            level >= 1 && level <= fruits.Length ? fruits[level - 1] : null;
    }
}
