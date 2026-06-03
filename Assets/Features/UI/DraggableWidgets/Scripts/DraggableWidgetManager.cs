using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TruOS.Features.DraggableWidgets
{
    /// <summary>
    /// Centralizes drag-and-drop lifecycle for <see cref="WC_DragSubject"/> instances.
    /// Draggable subjects push state into the manager; area subjects subscribe to its events
    /// so they only run hit-tests while a drag is actually in progress.
    /// </summary>
    public class DraggableWidgetManager : MonoBehaviour
    {
        #region Public Events
        public event Action<WC_DragSubject, PointerEventData> OnDragStarted;
        public event Action<WC_DragSubject, PointerEventData> OnDragUpdated;
        public event Action<WC_DragSubject, PointerEventData> OnDragEnded;
        #endregion

        #region Public Properties
        public static DraggableWidgetManager Instance
        {
            get
            {
                if (!s_Instance)
                    s_Instance = FindFirstObjectByType<DraggableWidgetManager>();
                return s_Instance;
            }
        }
        public WC_DragSubject Current { get; private set; }
        public PointerEventData CurrentPointer { get; private set; }
        public bool IsDragging => Current != null;
        public RectTransform CanvasRT => _canvasRT;
        #endregion

        #region Serialized Fields
        [Header("Canvas")]
        [SerializeField] private Canvas _canvas;
        [Header("Draggable Placeholder")]
        [SerializeField] private RectTransform _draggablePlaceholder;
        [SerializeField, Min(0)] private int _initialPoolSize = 2;
        #endregion

        #region Private Fields
        private RectTransform _canvasRT;
        private readonly Stack<RectTransform> _placeholderPool = new();
        private static DraggableWidgetManager s_Instance;
        #endregion

        #region Unity Lifecycle
        private void Awake()
        {
            // Singleton
            if (s_Instance != null && s_Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            s_Instance = this;

            // Canvas
            if (!_canvasRT)
                _canvasRT = _canvas.GetComponent<RectTransform>();

            PrewarmPool();
        }

        private void OnDestroy()
        {
            if (s_Instance == this) s_Instance = null;
        }
        #endregion

        #region Public Methods
        public RectTransform GetPlaceholder(RectTransform referenceRT)
        {
            if (!_draggablePlaceholder)
            {
                Debug.LogWarning(
                    $"[{nameof(DraggableWidgetManager)}] No draggable placeholder prefab assigned.", this);
                return null;
            }

            // Skip any pooled instances that were destroyed externally.
            RectTransform placeholder = null;
            while (_placeholderPool.Count > 0)
            {
                placeholder = _placeholderPool.Pop();
                if (placeholder)
                    break;
            }
            if (!placeholder)
                placeholder = InstantiatePlaceholder(active: true);

            placeholder.gameObject.SetActive(true);
            placeholder.SetParent(referenceRT.parent, false);
            placeholder.SetSiblingIndex(referenceRT.GetSiblingIndex());
            Vector2 size = referenceRT.rect.size;
            placeholder.sizeDelta = referenceRT.sizeDelta;
            placeholder.localPosition = referenceRT.localPosition;
            placeholder.localRotation = referenceRT.localRotation;
            var layoutElement = placeholder.GetComponent<LayoutElement>();
            if (layoutElement)
            {
                layoutElement.preferredWidth = size.x;
                layoutElement.preferredHeight = size.y;
            }
            return placeholder;
        }

        public void ReturnPlaceholder(RectTransform placeholder)
        {
            if (!placeholder) return;
            placeholder.SetParent(transform, false);
            placeholder.gameObject.SetActive(false);
            _placeholderPool.Push(placeholder);
        }
        #endregion

        #region Private Methods
        private void PrewarmPool()
        {
            if (!_draggablePlaceholder) return;
            for (int i = 0; i < _initialPoolSize; i++)
                _placeholderPool.Push(InstantiatePlaceholder());
        }

        private RectTransform InstantiatePlaceholder(bool active = false)
        {
            var instance = Instantiate(_draggablePlaceholder, transform);
            instance.gameObject.SetActive(active);
            return instance;
        }

        internal void NotifyDragStarted(WC_DragSubject subject, PointerEventData eventData)
        {
            Current = subject;
            CurrentPointer = eventData;
            OnDragStarted?.Invoke(subject, eventData);
        }

        internal void NotifyDragUpdated(WC_DragSubject subject, PointerEventData eventData)
        {
            if (Current != subject) return;
            CurrentPointer = eventData;
            OnDragUpdated?.Invoke(subject, eventData);
        }

        internal void NotifyDragEnded(WC_DragSubject subject, PointerEventData eventData)
        {
            if (Current != subject) return;
            CurrentPointer = eventData;
            try
            {
                OnDragEnded?.Invoke(subject, eventData);
            }
            finally
            {
                Current = null;
                CurrentPointer = null;
            }
        }
        #endregion
    }
}
