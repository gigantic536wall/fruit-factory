namespace FruitFactory.Core.Interfaces
{
    /// <summary>Локальное хранилище строк по ключу (PlayerPrefs в игре, словарь в тестах).</summary>
    public interface ISaveStorage
    {
        /// <summary>null — записи нет.</summary>
        string Read(string key);

        void Write(string key, string value);

        void Delete(string key);
    }
}
