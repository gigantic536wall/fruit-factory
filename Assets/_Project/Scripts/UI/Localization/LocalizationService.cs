using System;
using System.Collections.Generic;
using FruitFactory.Core.Logging;
using FruitFactory.Gameplay.Data;

namespace FruitFactory.UI.Localization
{
    /// <summary>
    /// Тексты на текущем языке. Язык пока задаётся в настройках (debug); в Ф7 придёт из SDK (требование 2.14).
    /// Нет перевода — возвращается «#ключ» и пишется предупреждение (тест не даёт таким ключам попасть в билд).
    /// </summary>
    public sealed class LocalizationService
    {
        private readonly Dictionary<string, LocalizationTable.Entry> _entries = new Dictionary<string, LocalizationTable.Entry>();
        private readonly HashSet<string> _reported = new HashSet<string>();

        public LocalizationService(LocalizationTable table, Language language)
        {
            foreach (var entry in table.entries)
                if (entry != null && !string.IsNullOrEmpty(entry.key))
                    _entries[entry.key] = entry;
            Current = language;
        }

        public event Action Changed;

        public Language Current { get; private set; }

        public void SetLanguage(Language language)
        {
            if (Current == language)
                return;
            Current = language;
            Changed?.Invoke();
        }

        public bool Has(string key) => _entries.ContainsKey(key);

        public string Get(string key)
        {
            if (_entries.TryGetValue(key, out var entry))
            {
                var text = Current == Language.Ru ? entry.ru : entry.en;
                if (!string.IsNullOrEmpty(text))
                    return text;
            }

            if (_reported.Add(key))
                GameLog.Warning(nameof(LocalizationService), $"Нет перевода «{key}» ({Current}).");
            return "#" + key;
        }

        public string Format(string key, params object[] args) => string.Format(Get(key), args);

        /// <summary>Язык по коду из SDK или браузера: «ru», «be», «kk», «uk», «uz» → русский, остальное → английский.</summary>
        public static Language FromCode(string code)
        {
            if (string.IsNullOrEmpty(code))
                return Language.Ru;
            code = code.ToLowerInvariant();
            return code.StartsWith("ru") || code.StartsWith("be") || code.StartsWith("kk") || code.StartsWith("uk") ||
                   code.StartsWith("uz")
                ? Language.Ru
                : Language.En;
        }
    }
}
