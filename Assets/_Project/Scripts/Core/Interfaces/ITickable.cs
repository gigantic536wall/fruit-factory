namespace FruitFactory.Core.Interfaces
{
    /// <summary>Получает кадр от TickRunner вместо собственного Update().</summary>
    public interface ITickable
    {
        void Tick(float deltaTime);
    }
}
