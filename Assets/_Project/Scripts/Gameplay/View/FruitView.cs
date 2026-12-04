using System;
using FruitFactory.Gameplay.Data;
using UnityEngine;

namespace FruitFactory.Gameplay.View
{
    /// <summary>
    /// Один префаб на все фрукты: спрайт и размер берутся из FruitData. Только показывает —
    /// куда и когда двигаться, решает BoardView.
    /// </summary>
    public sealed class FruitView : MonoBehaviour
    {
        private const string FruitsLayer = "Fruits";
        private const string DragLayer = "Drag";

        [SerializeField] private SpriteRenderer _renderer;
        [Tooltip("Галочка «нужно для заказа» — форма, а не цвет (доступность).")]
        [SerializeField] private SpriteRenderer _neededMark;

        public FruitData Data { get; private set; }

        public int Level => Data != null ? Data.level : 0;

        public Vector3 BaseScale { get; private set; } = Vector3.one;

        public SpriteRenderer Renderer => _renderer;

        /// <summary>Делегат возврата в пул, созданный один раз: анимации передают его как OnComplete без выделения памяти.</summary>
        public Action ReleaseAction { get; private set; }

        public void Bind(Action<FruitView> release)
        {
            ReleaseAction = () => release(this);
        }

        public void Setup(FruitData data)
        {
            Data = data;
            _renderer.sprite = data.sprite;
            _renderer.color = Color.white;
            _renderer.sortingLayerName = FruitsLayer;
            BaseScale = Vector3.one * data.scale;
            transform.localScale = BaseScale;
            SetNeeded(false);
        }

        public void SetNeeded(bool needed)
        {
            if (_neededMark != null)
                _neededMark.enabled = needed;
        }

        public void SetDragging(bool dragging)
        {
            _renderer.sortingLayerName = dragging ? DragLayer : FruitsLayer;
            if (_neededMark != null)
                _neededMark.sortingLayerName = _renderer.sortingLayerName;
        }

        public void SetDimmed(bool dimmed, Color dimColor) =>
            _renderer.color = dimmed ? dimColor : Color.white;
    }
}
