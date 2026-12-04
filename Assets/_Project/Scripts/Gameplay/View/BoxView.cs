using System;
using UnityEngine;

namespace FruitFactory.Gameplay.View
{
    /// <summary>Деревянный ящик-препятствие на клетке. Открывается слиянием в соседней клетке.</summary>
    public sealed class BoxView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _renderer;

        public Action ReleaseAction { get; private set; }

        public SpriteRenderer Renderer => _renderer;

        public void Bind(Action<BoxView> release)
        {
            ReleaseAction = () => release(this);
        }
    }
}
