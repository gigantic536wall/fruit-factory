using TMPro;
using UnityEngine;

namespace FruitFactory.UI.Localization
{
    /// <summary>Подпись по ключу: обновляется при смене языка. Для текстов с числами экраны зовут Format сами.</summary>
    [RequireComponent(typeof(TMP_Text))]
    public sealed class LocalizedText : MonoBehaviour
    {
        [SerializeField] private string _key;

        private LocalizationService _localization;
        private TMP_Text _text;

        public void Init(LocalizationService localization, string key)
        {
            if (_localization != null)
                _localization.Changed -= Refresh;
            _localization = localization;
            _key = key;
            _text = GetComponent<TMP_Text>();
            _localization.Changed += Refresh;
            Refresh();
        }

        private void OnDestroy()
        {
            if (_localization != null)
                _localization.Changed -= Refresh;
        }

        private void Refresh() => _text.text = _localization.Get(_key);
    }
}
