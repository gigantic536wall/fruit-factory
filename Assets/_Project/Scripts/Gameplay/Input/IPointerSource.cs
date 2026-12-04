using UnityEngine;

namespace FruitFactory.Gameplay.Input
{
    /// <summary>Сырые данные касаний и мыши за кадр; в тестах подменяется фейком.</summary>
    public interface IPointerSource
    {
        int TouchCount { get; }

        Touch GetTouch(int index);

        bool MouseHeld { get; }

        /// <summary>Кнопка нажата в этом кадре — ловит клики короче кадра.</summary>
        bool MouseDownThisFrame { get; }

        Vector2 MousePosition { get; }
    }
}
