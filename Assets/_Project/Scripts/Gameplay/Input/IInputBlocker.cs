using UnityEngine;

namespace FruitFactory.Gameplay.Input
{
    /// <summary>Интерфейс поверх поля: открыт экран или палец на кнопке — поле касание не получает.</summary>
    public interface IInputBlocker
    {
        bool IsBlocked(Vector2 screen);
    }
}
