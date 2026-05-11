using UnityEngine;
using UnityEngine.UI;

namespace TruOS.TrubaseUI.Features.Configurator
{
    [RequireComponent(typeof(Button))]
    public class WC_CloseButton : MonoBehaviour
    {
        [SerializeField] private GameObject _target;

        private Button _button;

        private void Start()
        {
            _button = GetComponent<Button>();
            _button.onClick.AddListener(UI_OnClose);
        }

        private void OnDestroy()
        {
            if (_button != null)
                _button.onClick.RemoveListener(UI_OnClose);
        }

        private void UI_OnClose()
        {
            if (_target != null)
                _target.SetActive(false);
        }
    }
}
