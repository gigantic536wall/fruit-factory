using System;
using UnityEngine;

namespace FruitFactory.Core.Interfaces
{
    /// <summary>
    /// Один указатель — палец или мышь — в экранных пикселях. Второй палец игнорируется.
    /// Жест: Pressed → Moved* → Released, либо Canceled (пауза, отмена системой).
    /// </summary>
    public interface IPointerInput
    {
        event Action<Vector2> Pressed;
        event Action<Vector2> Moved;
        event Action<Vector2> Released;
        event Action Canceled;

        bool IsPressed { get; }

        Vector2 Position { get; }

        /// <summary>Прервать текущий жест: Canceled вместо Released, новый жест — только после отпускания.</summary>
        void Cancel();
    }
}
