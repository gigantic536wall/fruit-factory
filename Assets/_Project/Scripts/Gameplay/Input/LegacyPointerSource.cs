using UnityEngine;

namespace FruitFactory.Gameplay.Input
{
    /// <summary>Касания и мышь из старого Input Manager (D12).</summary>
    public sealed class LegacyPointerSource : IPointerSource
    {
        public LegacyPointerSource()
        {
            // Иначе в мобильном браузере касание приходит дважды: как палец и как мышь.
            UnityEngine.Input.simulateMouseWithTouches = false;
        }

        public int TouchCount => UnityEngine.Input.touchCount;

        public Touch GetTouch(int index) => UnityEngine.Input.GetTouch(index);

        public bool MouseHeld => UnityEngine.Input.GetMouseButton(0);

        public bool MouseDownThisFrame => UnityEngine.Input.GetMouseButtonDown(0);

        public Vector2 MousePosition => UnityEngine.Input.mousePosition;
    }
}
