using System;
using FruitFactory.Core.Interfaces;
using FruitFactory.Core.Logging;
using UnityEngine;

namespace FruitFactory.Gameplay.Layout
{
    /// <summary>
    /// Держит актуальную раскладку: при смене размера экрана или безопасной зоны пересчитывает
    /// BoardLayout, подгоняет ортографическую камеру и ставит якоря ящика, заказов и верхней полосы.
    /// Тикает в фазе View у TickRunner, поэтому поворот посреди уровня перестраивает экран без перезапуска.
    /// </summary>
    public sealed class LayoutRig : MonoBehaviour, ITickable
    {
        [SerializeField] private Camera _camera;
        [SerializeField] private Transform _crateAnchor;
        [SerializeField] private Transform _ordersAnchor;
        [SerializeField] private Transform _topBarAnchor;

        private LayoutSpec _spec;
        private Vector2 _lastScreen;
        private Rect _lastSafeArea;

        public event Action<BoardLayout> LayoutChanged;

        public BoardLayout Current { get; private set; }

        public Transform CrateAnchor => _crateAnchor;

        public Transform OrdersAnchor => _ordersAnchor;

        public Transform TopBarAnchor => _topBarAnchor;

        public void Init(LayoutSpec spec)
        {
            if (spec == null)
            {
                GameLog.Error(nameof(LayoutRig), "Init: LayoutSpec не передан.");
                return;
            }

            if (_camera == null)
                GameLog.Error(nameof(LayoutRig), "Init: камера не назначена в инспекторе.");

            _spec = spec;
            Apply(new Vector2(Screen.width, Screen.height), Screen.safeArea);
        }

        public void Tick(float deltaTime)
        {
            if (_spec == null)
                return;

            var screen = new Vector2(Screen.width, Screen.height);
            var safeArea = Screen.safeArea;
            if (screen != _lastScreen || safeArea != _lastSafeArea)
                Apply(screen, safeArea);
        }

        /// <summary>Пересчитать раскладку под заданный экран; Tick вызывает его сам при изменениях.</summary>
        public void Apply(Vector2 screen, Rect safeArea)
        {
            if (_spec == null || screen.x <= 0f || screen.y <= 0f)
                return;

            _lastScreen = screen;
            _lastSafeArea = safeArea;
            Current = BoardLayout.Compute(_spec, screen, safeArea);

            if (_camera != null)
            {
                _camera.orthographic = true;
                _camera.orthographicSize = Current.OrthographicSize;
                var position = Current.CameraPosition;
                _camera.transform.position = new Vector3(position.x, position.y, _camera.transform.position.z);
            }

            Place(_crateAnchor, Current.Crate);
            Place(_ordersAnchor, Current.Orders);
            Place(_topBarAnchor, Current.TopBar);
            LayoutChanged?.Invoke(Current);
        }

        private void Place(Transform anchor, Rect screenRect)
        {
            if (anchor == null)
                return;
            var world = Current.ScreenToWorld(screenRect.center);
            anchor.position = new Vector3(world.x, world.y, anchor.position.z);
        }
    }
}
