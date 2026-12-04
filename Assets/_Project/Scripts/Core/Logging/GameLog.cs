using System.Diagnostics;
using Debug = UnityEngine.Debug;

namespace FruitFactory.Core.Logging
{
    /// <summary>
    /// Единая точка логов с тегом системы. Info есть только в редакторе и dev-сборках,
    /// Warning и Error — всегда.
    /// </summary>
    public static class GameLog
    {
        [Conditional("UNITY_EDITOR"), Conditional("DEBUG")]
        public static void Info(string tag, string message) => Debug.Log(Format(tag, message));

        public static void Warning(string tag, string message) => Debug.LogWarning(Format(tag, message));

        public static void Error(string tag, string message) => Debug.LogError(Format(tag, message));

        private static string Format(string tag, string message) => "[" + tag + "] " + message;
    }
}
