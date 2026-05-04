using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace TruOS.TrubaseUI.Features.UI.Joints
{
    [ExecuteAlways]
    public class WC_JointSlider : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private RectTransform _fillRT;
        [SerializeField] private RectTransform _fillMaskRT;
        [SerializeField] private RectTransform _fillAreaRT;
        [SerializeField] private RectTransform _handleRT;
        [SerializeField] private TMP_Text _jointLabelText;
        [SerializeField] private TMP_Text _valueText;
        [SerializeField] private float _minValue = -360f;
        [SerializeField] private float _maxValue = 360f;
        [SerializeField] private float _lerpSpeed = 12f;

        public float Value;
        public Action<float> OnValueChanged;

        private float _displayValue;
        public float DisplayValue => _displayValue;
        private bool _isDragging;
        private bool _isLocked;
        private float _dragLocalOffset;
        private Camera _dragCamera;

        #region Unity Lifecycle

        void Awake()
        {
            if (_fillRT && _fillAreaRT && Application.isPlaying)
            {
                _fillRT.sizeDelta = new Vector2(_fillAreaRT.rect.width * 0.5f, _fillRT.sizeDelta.y);
            }
        }

        void OnEnable()
        {
            _displayValue = Value;
            ApplyVisuals(_displayValue);
        }

        void LateUpdate()
        {
            if (_isDragging)
                UpdateValueFromMouse();

            if (Mathf.Approximately(_displayValue, Value))
            {
                _displayValue = Value;
                return;
            }

            _displayValue = Application.isPlaying
                ? Mathf.Lerp(_displayValue, Value, _lerpSpeed * Time.deltaTime)
                : Value;

            if (Mathf.Abs(_displayValue - Value) < 0.01f)
                _displayValue = Value;

            ApplyVisuals(_displayValue);
        }

        #endregion

        #region Public API

        public void Initialize(string jointName, float initialValue)
        {
            if (_jointLabelText) _jointLabelText.text = jointName;
            SetValue(initialValue);
        }

        public void Initialize(string jointName, float initialValue, float min, float max)
        {
            _minValue = min;
            _maxValue = max;
            if (_jointLabelText) _jointLabelText.text = jointName;
            SetValue(initialValue);
        }

        public void Lock() => _isLocked = true;
        public void Unlock() => _isLocked = false;

        public void SetValue(float value)
        {
            if (_isDragging || _isLocked) return;
            Value = Mathf.Clamp(value, _minValue, _maxValue);
        }

        public void SetValueImmediate(float value)
        {
            Value = Mathf.Clamp(value, _minValue, _maxValue);
            _displayValue = Value;
            ApplyVisuals(_displayValue);
        }

        #endregion

        #region Drag Handling

        public void OnPointerDown(PointerEventData eventData)
        {
            _isDragging = true;
            _isLocked = true;
            _dragCamera = eventData.pressEventCamera;

            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _fillAreaRT, eventData.position, _dragCamera, out Vector2 pointerLocal);

            Rect rect = _fillAreaRT.rect;
            float handleNormalized = (Value - _minValue) / (_maxValue - _minValue);
            float handleLocalX = Mathf.Lerp(rect.xMin, rect.xMax, handleNormalized);
            _dragLocalOffset = handleLocalX - pointerLocal.x;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _isDragging = false;
        }

        private void UpdateValueFromMouse()
        {
            if (!_fillAreaRT) return;

            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _fillAreaRT, Pointer.current.position.value, _dragCamera, out Vector2 localPoint);

            Rect rect = _fillAreaRT.rect;
            float correctedX = localPoint.x + _dragLocalOffset;
            float normalized = Mathf.Clamp01((correctedX - rect.xMin) / rect.width);
            Value = Mathf.Lerp(_minValue, _maxValue, normalized);
            OnValueChanged?.Invoke(Value);
        }

        #endregion

        #region Visuals

        private void ApplyVisuals(float value)
        {
            if (_fillMaskRT && _fillAreaRT)
            {
                float midPoint = (_maxValue + _minValue) * 0.5f;
                float ratio = Mathf.Abs(value - midPoint) / (_maxValue - midPoint);
                Vector2 pivot = new(value > midPoint ? 0f : 1f, 0.5f);

                _fillMaskRT.sizeDelta = new Vector2(ratio * _fillAreaRT.sizeDelta.x * 0.5f, _fillMaskRT.sizeDelta.y);
                _fillRT.pivot = pivot;
                _fillRT.position = _fillAreaRT.position;
                _fillMaskRT.pivot = pivot;
                _fillMaskRT.position = _fillAreaRT.position;
            }

            if (_handleRT && _fillAreaRT)
            {
                float normalized = (value - _minValue) / (_maxValue - _minValue);
                float halfWidth = _fillAreaRT.rect.width * 0.5f;
                float x = Mathf.Lerp(-halfWidth, halfWidth, normalized);
                _handleRT.anchoredPosition = new Vector2(x, _handleRT.anchoredPosition.y);
            }

            if (_valueText)
                _valueText.text = value.ToString("F2") + "°";
        }

        #endregion
    }
}
