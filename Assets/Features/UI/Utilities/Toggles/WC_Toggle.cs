using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace TruOS.Features.UI
{
    public class WC_Toggle : MonoBehaviour
    {
        [SerializeField] private Vector3 _onPosition;
        [SerializeField] private RectTransform _toggleRT;

        [SerializeField] private RectTransform _offTextPose;
        [SerializeField] private Transform _offText;
        [SerializeField] private Button _offButton;

        [SerializeField] private RectTransform _onTextPose;
        [SerializeField] private Transform _onText;
        [SerializeField] private Button _onButton;

        public UnityAction<bool> OnValueChanged;
        private bool _isOn;

        void Start()
        {
            _onButton.onClick.AddListener(() => SetValue(true));
            _offButton.onClick.AddListener(() => SetValue(false));
        }

        void Update()
        {
            _offText.transform.position = _offTextPose.position;
            _onText.transform.position = _onTextPose.position;
            _toggleRT.anchoredPosition = Vector3.Lerp(
                _toggleRT.anchoredPosition,
                _isOn ? -_onPosition : _onPosition,
                0.3f);
        }

        public void SetValue(bool isOn, bool notify = true, bool snap = true)
        {
            _isOn = isOn;
            if (snap)
                _toggleRT.anchoredPosition = _isOn ? -_onPosition : _onPosition;
            if (notify)
                OnValueChanged?.Invoke(_isOn);
        }
    }
}