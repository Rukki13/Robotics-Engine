using TMPro;
using UnityEngine;

namespace TruOS.Features.UI.Program
{
    [RequireComponent(typeof(TMP_InputField))]
    public class WC_InputSource_Inputfield : WC_InputSource
    {
        private TMP_InputField _inputField;
        public TMP_InputField InputField
        {
            get
            {
                EnsureInitialized();
                return _inputField;
            }
        }

        protected override void Initialize()
        {
            _inputField = GetComponent<TMP_InputField>();
            _inputField.onValueChanged.RemoveAllListeners();
            _inputField.onValueChanged.AddListener(value => { OnValueChanged?.Invoke(value); });
        }

        protected override object GetValueInternal()
        {
            return _inputField.text;
        }

        protected override void SetValueInternal(object value)
        {
            _inputField.SetTextWithoutNotify(value?.ToString() ?? string.Empty);
        }

        protected override void ResetInternal()
        {
            _inputField.SetTextWithoutNotify(string.Empty);
        }
    }
}