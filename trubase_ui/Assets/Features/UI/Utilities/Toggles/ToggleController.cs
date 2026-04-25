using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace TruOS.TrubaseUI.Features.UI
{
    public class ToggleController : MonoBehaviour
    {

        [SerializeField] private Vector3 _onPosition;
        [SerializeField] private RectTransform _toggleRT;

        [SerializeField] private RectTransform _offTextPose;
        [SerializeField] private Transform _offText;
        [SerializeField] private Button _offButton;

        [SerializeField] private RectTransform _onTextPose;
        [SerializeField] private Transform _onText;
        [SerializeField] private Button _onButton;
        private bool _isOn;

        void Start()
        {
            _onButton.onClick.AddListener(IsOn);
            _offButton.onClick.AddListener(IsOff);
        }
        void Update()
        {
            _offText.transform.position = _offTextPose.position;
            _onText.transform.position = _onTextPose.position;
            if (_isOn)
                _toggleRT.anchoredPosition = Vector3.Lerp(_toggleRT.anchoredPosition, -_onPosition, 0.1f);
            else
                _toggleRT.anchoredPosition = Vector3.Lerp(_toggleRT.anchoredPosition, _onPosition, 0.1f);

        }
        private void IsOn()
        {
            _isOn = true;
        }
        private void IsOff()
        {
            _isOn = false;
        }

    }
}