using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TruOS.Features.Auth.UI
{
    /// <summary>Reusable password input with a show/hide eye toggle.</summary>
    public class WC_PasswordField : MonoBehaviour
    {
        [SerializeField] private TMP_InputField _input;
        [SerializeField] private Button _toggle;
        [SerializeField] private Image _toggleIcon;
        [SerializeField] private Sprite _eyeOpen;
        [SerializeField] private Sprite _eyeClosed;

        private bool _revealed;

        public string Text
        {
            get => _input.text;
            set => _input.SetTextWithoutNotify(value);
        }

        private void Awake()
        {
            ApplyMask();
            _toggle.onClick.AddListener(ToggleReveal);
        }

        private void OnDestroy() => _toggle.onClick.RemoveListener(ToggleReveal);

        public void SetInteractable(bool interactable) => _input.interactable = interactable;

        private void ToggleReveal()
        {
            _revealed = !_revealed;
            ApplyMask();
        }

        private void ApplyMask()
        {
            _input.contentType = _revealed
                ? TMP_InputField.ContentType.Standard
                : TMP_InputField.ContentType.Password;
            _input.ForceLabelUpdate();
            if (_toggleIcon != null)
                _toggleIcon.sprite = _revealed ? _eyeOpen : _eyeClosed;
        }
    }
}
