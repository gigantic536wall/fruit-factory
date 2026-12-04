#if PLUGIN_YG_2
using FruitFactory.Core;
using UnityEngine;

namespace FruitFactory.Yandex
{
    /// <summary>
    /// До загрузки сцены кладёт адаптер Яндекса в PlatformFactory.Override (D14). Только в билде: в редакторе игра
    /// работает на EditorPlatformService, чтобы тесты и отладка не зависели от симуляции плагина.
    /// </summary>
    public static class YandexPlatformRegistration
    {
#if !UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
#endif
        public static void Register()
        {
            YandexPlatformService service = null;
            PlatformFactory.Override = () =>
            {
                if (service != null)
                    return service;
                var runner = new GameObject("YandexPlatform").AddComponent<CoroutineRunner>();
                Object.DontDestroyOnLoad(runner.gameObject);
                service = new YandexPlatformService(runner);
                return service;
            };
        }

        /// <summary>Носитель корутины ожидания облака; своего Update не имеет.</summary>
        private sealed class CoroutineRunner : MonoBehaviour
        {
        }
    }
}
#endif
