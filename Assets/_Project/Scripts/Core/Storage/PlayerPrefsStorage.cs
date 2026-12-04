using FruitFactory.Core.Interfaces;
using UnityEngine;

namespace FruitFactory.Core.Storage
{
    /// <summary>
    /// Локальное хранилище на PlayerPrefs (в WebGL — IndexedDB браузера). Пишет сразу: PlayerPrefs.Save после записи,
    /// чтобы закрытие вкладки не теряло последнее действие.
    /// </summary>
    public sealed class PlayerPrefsStorage : ISaveStorage
    {
        public string Read(string key) => PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null;

        public void Write(string key, string value)
        {
            PlayerPrefs.SetString(key, value);
            PlayerPrefs.Save();
        }

        public void Delete(string key)
        {
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
        }
    }
}
