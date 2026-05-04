using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace TruOS.TrubaseUI.Features.UI.Sliders
{
    [ExecuteAlways]
    public class WC_Slider : MonoBehaviour
    {
        public enum FillMode
        {
            Stretch,
            Crop
        }

        public enum Direction
        {
            LeftToRight,
            RightToLeft,
            BottomToTop,
            TopToBottom
        }

        [Header("References")]
        [SerializeField, UnityEngine.Tooltip("The RectTransform that represents the filled portion of the slider.")]
        private RectTransform _fillRT;

        [SerializeField, UnityEngine.Tooltip("Parent container of the fill. Used to calculate normalized width and as the anchor reference in Crop mode.")]
        private RectTransform _fillAreaRT;

        [SerializeField, UnityEngine.Tooltip("The draggable handle RectTransform. Optional — the slider works without a handle.")]
        private RectTransform _handleRT;

        [SerializeField, UnityEngine.Tooltip("Parent container of the handle. Defines the slide range for pointer-to-value mapping.")]
        private RectTransform _handleAreaRT;

        [SerializeField, UnityEngine.Tooltip("PointerDragEvent component that forwards drag and click events to this slider.")]
        private PointerDragEvent _dragListener;

        [SerializeField, UnityEngine.Tooltip("Optional input field to update with the slider's value.")]
        private TMP_InputField _valueInputField;

        [Header("Settings")]
        [SerializeField, UnityEngine.Tooltip("The direction the slider fills from minimum to maximum value.")]
        private Direction _direction = Direction.LeftToRight;

        [SerializeField, UnityEngine.Tooltip("Stretch: drives the fill's sizeDelta. Crop: drives the fill's anchors to clip the image.")]
        private FillMode _fillMode = FillMode.Stretch;

        [SerializeField, UnityEngine.Tooltip("Minimum value of the slider range.")]
        private float _minValue;

        [SerializeField, UnityEngine.Tooltip("Maximum value of the slider range.")]
        private float _maxValue = 1f;

        [SerializeField, UnityEngine.Tooltip("When enabled, the slider value is rounded to the nearest integer.")]
        private bool _wholeNumbers;

        [SerializeField, UnityEngine.Tooltip("Current value of the slider, clamped between min and max.")]
        private float _value;

        [Header("Fill")]
        [SerializeField, UnityEngine.Tooltip("Inset padding applied to the fill on each axis. X shrinks the slide-axis, Y shrinks the cross-axis.")]
        private Vector2 _fillPadding;

        [Header("Damping")]
        [SerializeField, UnityEngine.Tooltip("Interpolation speed for visual smoothing. Higher values reach the target faster.")]
        private float _lerpSpeed = 12f;

        [SerializeField, UnityEngine.Tooltip("When enabled, the handle and fill snap to the target value instantly without damping.")]
        private bool _instant;

        [Header("Handle")]
        [SerializeField, UnityEngine.Tooltip("When enabled, the handle stretches to fill the cross-axis via anchors. When disabled, only the slide-axis anchor is driven.")]
        private bool _stretchHandle = true;

        public Action<float> OnValueChanged;

        private DrivenRectTransformTracker _tracker;
        private Camera _dragCamera;
        private Vector2 _pointerOffset;
        private float _displayValue;
        private bool _visualsDirty;

        private int Axis => _direction <= Direction.RightToLeft ? 0 : 1;
        private bool Reverse => _direction == Direction.RightToLeft || _direction == Direction.TopToBottom;

        #region Public Properties
        public float Value
        {
            get => _wholeNumbers ? Mathf.Round(_value) : _value;
            set => Set(value);
        }

        public float DisplayValue => _displayValue;

        public float NormalizedValue
        {
            get => Mathf.Approximately(_minValue, _maxValue) ? 0f : Mathf.InverseLerp(_minValue, _maxValue, Value);
            set => Value = Mathf.Lerp(_minValue, _maxValue, value);
        }

        public float MinValue
        {
            get => _minValue;
            set { _minValue = value; Set(_value); }
        }

        public float MaxValue
        {
            get => _maxValue;
            set { _maxValue = value; Set(_value); }
        }

        public bool WholeNumbers
        {
            get => _wholeNumbers;
            set { _wholeNumbers = value; Set(_value); }
        }

        public FillMode Mode
        {
            get => _fillMode;
            set { _fillMode = value; ApplyVisuals(_displayValue); }
        }

        public bool Instant
        {
            get => _instant;
            set => _instant = value;
        }

        public Direction SliderDirection
        {
            get => _direction;
            set { _direction = value; ApplyVisuals(_displayValue); }
        }

        public bool IsInteractable { get; set; }
        #endregion

        #region Unity Lifecycle
        void Awake()
        {
            if (_dragListener)
            {
                _dragListener.OnDragBegin += OnDragBegin;
                _dragListener.OnDragging += OnDrag;
                _dragListener.OnClick += OnClick;
            }
            if (_valueInputField)
            {
                _valueInputField.onValueChanged.AddListener(UI_ValueInputFieldChanged);
            }
        }

        void OnDestroy()
        {
            if (_dragListener)
            {
                _dragListener.OnDragBegin -= OnDragBegin;
                _dragListener.OnDragging -= OnDrag;
                _dragListener.OnClick -= OnClick;
            }
            if (_valueInputField)
            {
                _valueInputField.onValueChanged.RemoveListener(UI_ValueInputFieldChanged);
            }
        }

        void OnEnable()
        {
            _value = ClampValue(_value);
            _displayValue = Value;
            ApplyVisuals(_displayValue);
        }

        void OnDisable()
        {
            _tracker.Clear();
        }

        void LateUpdate()
        {
            if (!_visualsDirty)
                return;

            float target = Value;

            if (_instant || !Application.isPlaying)
            {
                _displayValue = target;
                _visualsDirty = false;
            }
            else
            {
                _displayValue = Mathf.Lerp(_displayValue, target, _lerpSpeed * Time.deltaTime);

                if (Mathf.Abs(_displayValue - target) < 0.0001f)
                {
                    _displayValue = target;
                    _visualsDirty = false;
                }
            }

            ApplyVisuals(_displayValue);
        }

#if UNITY_EDITOR
        void OnValidate()
        {
            if (_wholeNumbers)
            {
                _minValue = Mathf.Round(_minValue);
                _maxValue = Mathf.Round(_maxValue);
            }
            _value = ClampValue(_value);

            if (isActiveAndEnabled)
            {
                _displayValue = Value;
                ApplyVisuals(_displayValue);
            }
        }
#endif

        void OnRectTransformDimensionsChange()
        {
            if (isActiveAndEnabled)
                ApplyVisuals(_displayValue);
        }
        #endregion

        #region Public API
        public void SetValueWithoutNotify(float input)
        {
            Set(input, sendCallback: false);
        }

        public void SetValueImmediate(float input)
        {
            float newValue = ClampValue(input);
            _value = newValue;
            _displayValue = Value;
            _visualsDirty = false;
            ApplyVisuals(_displayValue);
            OnValueChanged?.Invoke(newValue);
        }

        public void SetValueImmediateWithoutNotify(float input)
        {
            float newValue = ClampValue(input);
            _value = newValue;
            _displayValue = Value;
            _visualsDirty = false;
            ApplyVisuals(_displayValue);
        }
        #endregion

        #region Drag Handling
        private void OnClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left)
                return;

            _dragCamera = eventData.pressEventCamera;
            _pointerOffset = Vector2.zero;
            ApplyPointerPosition(eventData);
        }

        private void OnDragBegin(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left)
                return;

            _dragCamera = eventData.pressEventCamera;
            _pointerOffset = Vector2.zero;

            if (_handleRT && RectTransformUtility.RectangleContainsScreenPoint(_handleRT, eventData.pressPosition, _dragCamera))
            {
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_handleRT, eventData.pressPosition, _dragCamera, out Vector2 localMouse))
                    _pointerOffset = localMouse;
            }
            else
            {
                ApplyPointerPosition(eventData);
            }
        }

        private void OnDrag(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left)
                return;

            ApplyPointerPosition(eventData);
        }

        private void ApplyPointerPosition(PointerEventData eventData)
        {
            RectTransform clickRect = _handleAreaRT ? _handleAreaRT : _fillAreaRT;
            if (!clickRect) return;

            int axis = Axis;
            float size = clickRect.rect.size[axis];
            if (size <= 0) return;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(clickRect, eventData.position, _dragCamera, out Vector2 localCursor))
                return;

            localCursor -= clickRect.rect.position;
            float val = Mathf.Clamp01((localCursor[axis] - _pointerOffset[axis]) / size);
            NormalizedValue = Reverse ? 1f - val : val;
        }

        private void UI_ValueInputFieldChanged(string input)
        {
            if (!float.TryParse(input, out float parsed))
                return;
            Set(parsed);
        }
        #endregion

        #region Internal
        private float ClampValue(float input)
        {
            float clamped = Mathf.Clamp(input, _minValue, _maxValue);
            return _wholeNumbers ? Mathf.Round(clamped) : clamped;
        }

        private void Set(float input, bool sendCallback = true)
        {
            float newValue = ClampValue(input);
            if (_value == newValue)
                return;

            _value = newValue;
            _visualsDirty = true;

            if (sendCallback)
                OnValueChanged?.Invoke(newValue);
        }

        private void ApplyVisuals(float displayValue)
        {
            _tracker.Clear();

            float normalized = Mathf.Approximately(_minValue, _maxValue)
                ? 0f
                : Mathf.InverseLerp(_minValue, _maxValue, displayValue);

            int axis = Axis;
            bool reverse = Reverse;

            int crossAxis = 1 - axis;

            // Padding: X applies to slide axis, Y applies to cross axis
            float slidePad = _fillPadding.x * 2f;
            float crossPad = _fillPadding.y * 2f;

            if (_fillRT && _fillAreaRT)
            {
                Rect areaRect = _fillAreaRT.rect;
                float availableSlide = areaRect.size[axis] - slidePad;

                switch (_fillMode)
                {
                    case FillMode.Crop:
                        _tracker.Add(this, _fillRT,
                            DrivenTransformProperties.Anchors |
                            DrivenTransformProperties.Pivot |
                            DrivenTransformProperties.SizeDelta);

                        Vector2 fillPivot = _fillRT.pivot;
                        fillPivot[crossAxis] = 0.5f;
                        Vector2 anchorMin = Vector2.zero;
                        Vector2 anchorMax = Vector2.one;

                        if (reverse)
                        {
                            fillPivot[axis] = 1f;
                            anchorMin[axis] = 1f - normalized;
                        }
                        else
                        {
                            fillPivot[axis] = 0f;
                            anchorMax[axis] = normalized;
                        }

                        _fillRT.pivot = fillPivot;
                        _fillRT.anchorMin = anchorMin;
                        _fillRT.anchorMax = anchorMax;

                        // sizeDelta offsets from the anchor-defined rect
                        Vector2 cropSizeDelta = Vector2.zero;
                        cropSizeDelta[axis] = -slidePad;
                        cropSizeDelta[crossAxis] = -crossPad;
                        _fillRT.sizeDelta = cropSizeDelta;
                        break;

                    case FillMode.Stretch:
                        _tracker.Add(this, _fillRT,
                            DrivenTransformProperties.SizeDelta |
                            DrivenTransformProperties.Anchors |
                            DrivenTransformProperties.Pivot);

                        Vector2 stretchPivot = _fillRT.pivot;
                        stretchPivot[axis] = reverse ? 1f : 0f;
                        stretchPivot[crossAxis] = 0.5f;
                        _fillRT.pivot = stretchPivot;

                        Vector2 stretchAnchorMin = Vector2.zero;
                        Vector2 stretchAnchorMax = Vector2.one;
                        stretchAnchorMin[axis] = reverse ? 1f : 0f;
                        stretchAnchorMax[axis] = reverse ? 1f : 0f;
                        _fillRT.anchorMin = stretchAnchorMin;
                        _fillRT.anchorMax = stretchAnchorMax;

                        Vector2 sizeDelta = Vector2.zero;
                        sizeDelta[axis] = availableSlide * normalized;
                        sizeDelta[crossAxis] = -crossPad;
                        _fillRT.sizeDelta = sizeDelta;
                        break;
                }
            }

            if (_handleRT && _handleAreaRT)
            {
                float anchor = reverse ? 1f - normalized : normalized;
                Rect areaRect = _handleAreaRT.rect;

                if (_stretchHandle)
                {
                    _tracker.Add(this, _handleRT, DrivenTransformProperties.Anchors);
                    Vector2 handleAnchorMin = Vector2.zero;
                    Vector2 handleAnchorMax = Vector2.one;
                    handleAnchorMin[axis] = anchor;
                    handleAnchorMax[axis] = anchor;
                    _handleRT.anchorMin = handleAnchorMin;
                    _handleRT.anchorMax = handleAnchorMax;
                }
                else
                {
                    _tracker.Add(this, _handleRT,
                        DrivenTransformProperties.Anchors | DrivenTransformProperties.AnchoredPosition);

                    // Anchor to the handle area's origin edge so anchoredPosition (0,0) = value zero
                    float originAnchor = reverse ? 1f : 0f;
                    Vector2 handleAnchor = new Vector2(originAnchor, originAnchor);
                    handleAnchor[crossAxis] = 0.5f;
                    _handleRT.anchorMin = handleAnchor;
                    _handleRT.anchorMax = handleAnchor;

                    // Travel distance is the handle area's size on the slide axis
                    Vector2 pos = Vector2.zero;
                    pos[axis] = reverse ? -areaRect.size[axis] * normalized : areaRect.size[axis] * normalized;
                    _handleRT.anchoredPosition = pos;
                }
            }

            if (_valueInputField)
            {
                const string F2 = "F2";
                _valueInputField.SetTextWithoutNotify(_value.ToString(F2));
            }
        }

        #endregion
    }
}
