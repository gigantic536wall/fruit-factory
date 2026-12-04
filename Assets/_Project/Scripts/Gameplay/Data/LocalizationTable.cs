using System;
using UnityEngine;

namespace FruitFactory.Gameplay.Data
{
    /// <summary>Тексты игры: ключ → русский и английский. Ключи перечислены в UI.Localization.LocKeys.</summary>
    [CreateAssetMenu(menuName = "FruitFactory/Localization Table", fileName = "Loc_Main")]
    public sealed class LocalizationTable : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            public string key;
            [TextArea] public string ru;
            [TextArea] public string en;
        }

        public Entry[] entries = Array.Empty<Entry>();
    }
}
