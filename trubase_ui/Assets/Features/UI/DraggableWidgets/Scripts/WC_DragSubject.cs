using System;
using System.Collections.Generic;
using TruOS.Features.UI;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TruOS.Features.DraggableWidgets
{
    public enum DragSubjectMode
    {
        Area,
        Draggable,
        Both
    }

    /// <summary>
    /// Single drag-and-drop interaction component. Acts as a drop area, a draggable element, or both,
    /// based on <see cref="Mode"/>. Compatibility between areas and draggables is governed by
    /// tag rules in <see cref="DraggableWidgetsSettings"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public class WC_DragSubject : MonoBehaviour
    {
        [SerializeField] private DragSubjectMode mode = DragSubjectMode.Draggable;
        [SerializeField] private List<string> tags = new();

        [UnityEngine.Tooltip("Graphic used for area hit-testing. Required when Mode is Area or Both.")]
        [SerializeField] private Graphic areaGraphic;

        [UnityEngine.Tooltip("Drag input source. Required when Mode is Draggable or Both.")]
        [SerializeField] private PointerDragEvent dragSource;

        [Header("Area Events")]
        [HideInInspector] public UnityEvent<WC_DragSubject, PointerEventData> OnPointerEnter = new();
        [HideInInspector] public UnityEvent<WC_DragSubject, PointerEventData> OnPointerExit = new();
        [HideInInspector] public UnityEvent<WC_DragSubject, PointerEventData> OnDrop = new();

        [Header("Draggable Events")]
        [HideInInspector] public UnityEvent<PointerEventData> OnDragBegin = new();
        [HideInInspector] public UnityEvent<PointerEventData> OnDragUpdate = new();
        [HideInInspector] public UnityEvent<PointerEventData> OnDragEnd = new();
        [HideInInspector] public UnityEvent<WC_DragSubject, PointerEventData> OnEnteredArea = new();
        [HideInInspector] public UnityEvent<WC_DragSubject, PointerEventData> OnExitedArea = new();
        [HideInInspector] public UnityEvent<WC_DragSubject, PointerEventData> OnDroppedOnArea = new();

        public DragSubjectMode Mode => mode;
        public IReadOnlyList<string> Tags => tags;
        public Graphic AreaGraphic => areaGraphic;
        public PointerDragEvent DragSource => dragSource;

        public bool IsArea => mode == DragSubjectMode.Area || mode == DragSubjectMode.Both;
        public bool IsDraggable => mode == DragSubjectMode.Draggable || mode == DragSubjectMode.Both;
        public bool IsInCompatibleArea { get; private set; }

        internal void NotifyEnteredArea(WC_DragSubject area, PointerEventData eventData)
        {
            IsInCompatibleArea = true;
            OnEnteredArea?.Invoke(area, eventData);
        }
        internal void NotifyExitedArea(WC_DragSubject area, PointerEventData eventData)
        {
            IsInCompatibleArea = false;
            OnExitedArea?.Invoke(area, eventData);
        }
        internal void NotifyDroppedOnArea(WC_DragSubject area, PointerEventData eventData)
        {
            OnDroppedOnArea?.Invoke(area, eventData);
        }

        private DraggableWidgetManager _manager;
        private RectTransform _selfRT;

        // Per-drag area state
        private bool _engagedInDrag;
        private bool _pointerInside;

        // Per-drag draggable state (auto-move + placeholder)
        private Transform _originalParent;
        private int _originalSiblingIndex;
        private Vector2 _originalAnchoredPosition;
        private RectTransform _placeholder;
        private Vector3 _worldOffset;

        private void OnEnable()
        {
            _manager = DraggableWidgetManager.Instance;
            _selfRT = transform as RectTransform;

            if (IsDraggable)
            {
                if (dragSource == null)
                {
                    Debug.LogWarning(
                        $"[WC_DragSubject] {name}: Mode is {mode} but no PointerDragEvent is assigned. " +
                        "Drag input will not be received.", this);
                }
                else
                {
                    dragSource.OnDragBegin += HandleDragBegin;
                    dragSource.OnDragging += HandleDragging;
                    dragSource.OnDragEnd += HandleDragEnd;
                }
            }

            if (IsArea)
            {
                if (areaGraphic == null)
                {
                    Debug.LogWarning(
                        $"[WC_DragSubject] {name}: Mode is {mode} but no Graphic is assigned. " +
                        "Drop detection will not work.", this);
                }
                _manager.OnDragStarted += HandleAreaDragStarted;
                _manager.OnDragUpdated += HandleAreaDragUpdated;
                _manager.OnDragEnded += HandleAreaDragEnded;
            }
        }

        private void OnDisable()
        {
            if (IsDraggable && dragSource != null)
            {
                dragSource.OnDragBegin -= HandleDragBegin;
                dragSource.OnDragging -= HandleDragging;
                dragSource.OnDragEnd -= HandleDragEnd;
            }

            if (IsArea && _manager != null)
            {
                _manager.OnDragStarted -= HandleAreaDragStarted;
                _manager.OnDragUpdated -= HandleAreaDragUpdated;
                _manager.OnDragEnded -= HandleAreaDragEnded;
            }

            _engagedInDrag = false;
            _pointerInside = false;

            // If we get disabled mid-drag, clean up the placeholder/parent to avoid leaks.
            if (_placeholder != null) EndMovement();
        }

        private void HandleDragBegin(PointerEventData eventData)
        {
            BeginAutoMove(eventData);
            OnDragBegin?.Invoke(eventData);
            _manager.NotifyDragStarted(this, eventData);
        }

        private void HandleDragging(PointerEventData eventData)
        {
            FollowPointer(eventData);
            OnDragUpdate?.Invoke(eventData);
            _manager.NotifyDragUpdated(this, eventData);
        }

        private void HandleDragEnd(PointerEventData eventData)
        {
            OnDragEnd?.Invoke(eventData);
            _manager.NotifyDragEnded(this, eventData);
            EndMovement();
        }

        private void BeginAutoMove(PointerEventData eventData)
        {
            if (_selfRT == null) return;
            var canvasRT = _manager.CanvasRT;
            if (canvasRT == null)
            {
                Debug.LogWarning(
                    $"[WC_DragSubject] {name}: DraggableWidgetManager has no Canvas assigned. Auto-move skipped.",
                    this);
                return;
            }

            _originalParent = _selfRT.parent;
            _originalSiblingIndex = _selfRT.GetSiblingIndex();
            _originalAnchoredPosition = _selfRT.anchoredPosition;

            // Compute world-space offset between draggable and pointer so the grab point is preserved.
            if (RectTransformUtility.ScreenPointToWorldPointInRectangle(
                canvasRT, eventData.position, eventData.pressEventCamera, out var pointerWorld))
            {
                _worldOffset = _selfRT.position - pointerWorld;
            }
            else
            {
                _worldOffset = Vector3.zero;
            }

            // Spawn placeholder in the original layout slot, sized to match the draggable.
            _placeholder = _manager.GetPlaceholder(_selfRT);

            // Reparent the draggable to the overlay canvas. Preserve world position so it doesn't jump.
            _selfRT.SetParent(canvasRT, true);
            _selfRT.SetAsLastSibling();
        }

        private void FollowPointer(PointerEventData eventData)
        {
            if (_placeholder == null || _selfRT == null) return;
            var canvasRT = _manager.CanvasRT;
            if (canvasRT == null) return;

            if (RectTransformUtility.ScreenPointToWorldPointInRectangle(
                canvasRT, eventData.position, eventData.pressEventCamera, out var pointerWorld))
            {
                _selfRT.position = pointerWorld + _worldOffset;
            }
        }

        private void EndMovement()
        {
            if (_placeholder != null)
            {
                _manager.ReturnPlaceholder(_placeholder);
                _placeholder = null;
            }

            // If a drop handler already reparented us, leave the new placement in place.
            if (_selfRT != null && _originalParent != null
                && _selfRT.parent == _manager.CanvasRT)
            {
                _selfRT.SetParent(_originalParent, false);
                _selfRT.SetSiblingIndex(_originalSiblingIndex);
                _selfRT.anchoredPosition = _originalAnchoredPosition;
            }

            _originalParent = null;
        }

        private void HandleAreaDragStarted(WC_DragSubject source, PointerEventData eventData)
        {
            if (source == this || areaGraphic == null) return;

            var settings = DraggableWidgetsSettings.Instance;
            _engagedInDrag = settings != null && settings.IsCompatible(tags, source.Tags);
            _pointerInside = false;

            if (!_engagedInDrag) return;

            // Initial pointer-inside check so an area that already contains the press point
            // fires Enter immediately rather than waiting for the first move.
            if (ContainsPointer(eventData))
            {
                _pointerInside = true;
                OnPointerEnter?.Invoke(source, eventData);
                source.NotifyEnteredArea(this, eventData);
            }
        }

        private void HandleAreaDragUpdated(WC_DragSubject source, PointerEventData eventData)
        {
            if (!_engagedInDrag || source == this) return;

            bool inside = ContainsPointer(eventData);
            if (inside == _pointerInside) return;

            _pointerInside = inside;
            if (inside)
            {
                OnPointerEnter?.Invoke(source, eventData);
                source.NotifyEnteredArea(this, eventData);
            }
            else
            {
                OnPointerExit?.Invoke(source, eventData);
                source.NotifyExitedArea(this, eventData);
            }
        }

        private void HandleAreaDragEnded(WC_DragSubject source, PointerEventData eventData)
        {
            if (!_engagedInDrag || source == this)
            {
                _engagedInDrag = false;
                _pointerInside = false;
                return;
            }

            bool inside = ContainsPointer(eventData);
            if (inside)
            {
                if (!_pointerInside)
                {
                    OnPointerEnter?.Invoke(source, eventData);
                    source.NotifyEnteredArea(this, eventData);
                }
                OnDrop?.Invoke(source, eventData);
                source.NotifyDroppedOnArea(this, eventData);
                OnPointerExit?.Invoke(source, eventData);
                source.NotifyExitedArea(this, eventData);
            }
            else if (_pointerInside)
            {
                OnPointerExit?.Invoke(source, eventData);
                source.NotifyExitedArea(this, eventData);
            }

            _engagedInDrag = false;
            _pointerInside = false;
        }

        private bool ContainsPointer(PointerEventData eventData)
        {
            return RectTransformUtility.RectangleContainsScreenPoint(
                areaGraphic.rectTransform, eventData.position, eventData.pressEventCamera);
        }
    }
}
