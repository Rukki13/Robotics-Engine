using TruOS.Shared.Utilities.Logging;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TruOS.TrubaseUI.Features.UI.FloatingPanels
{
    public class WC_FloatingPanel : MonoBehaviour
    {
        [SerializeField]
        private RectTransform _panelRT;

        [SerializeField]
        private TMP_Text _titleText;

        [SerializeField]
        private RectTransform _contentRT;

        [SerializeField]
        private Graphic _dragHandle;

        [SerializeField]
        private Vector2 _padding = new(20f, 20f);
        private Vector2 _previousContentSize;
        private Transform _content;
        private ContentSizeListener _sizeListener;
        private PointerDragEvent _dragListener;
        private Canvas _parentCanvas;

        [Header("Widgets")]
        [SerializeField] private WC_FPW[] _widgets;

        [Header("Supported / Unsupported")]
        [UnityEngine.Tooltip("Root object for supported content. Shows up when content is set and supported")]
        [SerializeField] private GameObject _contentRoot;
        [UnityEngine.Tooltip("Root object for unsupported message. Shows up when content is not supported")]
        [SerializeField] private GameObject _unsupportedRoot;
        [UnityEngine.Tooltip("Text explaining unsupported message")]
        [SerializeField] private TMP_Text _unsupportedText;

        #region Unity Lifecycle

        private void Awake()
        {
            _parentCanvas = GetComponentInParent<Canvas>().rootCanvas;

            if (_dragHandle)
            {
                _dragListener = _dragHandle.GetComponent<PointerDragEvent>();
                if (_dragListener)
                {
                    _dragListener.OnDragging += OnDrag;
                    _dragListener.OnClick += OnHeaderClick;
                }
            }
        }

        private void OnDestroy()
        {
            if (_dragListener)
            {
                _dragListener.OnDragging -= OnDrag;
                _dragListener.OnClick -= OnHeaderClick;
            }
        }

        #endregion

        #region Public Methods
        public void Initialize(string title, RectTransform content)
        {
            ClearContent(true);
            _titleText.text = title;
            _content = content;
            content.SetParent(_contentRT, false);
            content.localPosition = Vector3.zero;

            if (!content.TryGetComponent(out _sizeListener))
                _sizeListener = content.gameObject.AddComponent<ContentSizeListener>();
            _sizeListener.OnSizeChanged += OnContentSizeChanged;

            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            ApplySize(content);
        }

        /// <summary>
        /// Mark this widget as supported or unsupported.
        /// </summary>
        public void SetSupported(bool supported, string reason = "Not supported")
        {
            if (_contentRoot != null) _contentRoot.SetActive(supported);
            if (_unsupportedRoot != null) _unsupportedRoot.SetActive(!supported);
            if (_unsupportedText != null) _unsupportedText.text = reason;
        }

        public T GetWidget<T>() where T : WC_FPW
        {
            foreach (var widget in _widgets)
            {
                if (widget is T)
                {
                    if (widget.IsBeingUsed)
                    {
                        MyLogger<WC_FloatingPanel>.StaticLogWarning($"Cannot get Widget of type {typeof(T).Name}: already in use. Ignoring...");
                        return null;
                    }
                    widget.gameObject.SetActive(true);
                    widget.IsBeingUsed = true;
                    return widget as T;
                }
            }
            return null;
        }

        public void ReturnWidget<T>() where T : WC_FPW
        {
            foreach (var widget in _widgets)
            {
                if (widget is T)
                {
                    if (!widget.IsBeingUsed)
                    {
                        MyLogger<WC_FloatingPanel>.StaticLogWarning($"Cannot return Widget of type {typeof(T).Name}: already in use. Ignoring...");
                        return;
                    }
                    widget.gameObject.SetActive(false);
                    widget.IsBeingUsed = false;
                    return;
                }
            }
        }

        public void ClearContent(bool destroy)
        {
            if (!_content)
                return;

            if (_sizeListener)
            {
                _sizeListener.OnSizeChanged -= OnContentSizeChanged;
                _sizeListener = null;
            }

            if (destroy)
                Destroy(_content.gameObject);
            else
                _content.SetParent(null);
            _content = null;
        }

        public T ContentAs<T>()
            where T : Component
        {
            return _content ? _content.GetComponent<T>() : null;
        }

        #endregion

        #region Private Methods

        private void OnHeaderClick(PointerEventData eventData)
        {
            // TODO: collapse/expand
        }

        private void OnDrag(PointerEventData eventData)
        {
            _panelRT.anchoredPosition += eventData.delta / _parentCanvas.scaleFactor;
            ClampToParent();
        }

        private void ClampToParent()
        {
            var parentRT = _panelRT.parent as RectTransform;
            if (!parentRT)
                return;

            Vector2 parentSize = parentRT.rect.size;
            Vector2 panelSize = _panelRT.rect.size;
            Vector2 pivot = _panelRT.pivot;
            Vector2 anchor = _panelRT.anchorMin;

            float minX = -pivot.x * panelSize.x;
            float maxX = (1f - pivot.x) * panelSize.x;
            float minY = -pivot.y * panelSize.y;
            float maxY = (1f - pivot.y) * panelSize.y;

            float parentMinX = -anchor.x * parentSize.x;
            float parentMaxX = (1f - anchor.x) * parentSize.x;
            float parentMinY = -anchor.y * parentSize.y;
            float parentMaxY = (1f - anchor.y) * parentSize.y;

            Vector2 pos = _panelRT.anchoredPosition;
            pos.x = Mathf.Clamp(pos.x, parentMinX - minX, parentMaxX - maxX);
            pos.y = Mathf.Clamp(pos.y, parentMinY - minY, parentMaxY - maxY);
            _panelRT.anchoredPosition = pos;
        }

        private void OnContentSizeChanged()
        {
            if (!_content)
                return;

            var contentRT = (RectTransform)_content;
            Vector2 size = GetContentSize(contentRT);

            if (size == _previousContentSize)
                return;

            _panelRT.sizeDelta = size + _padding * 2f;
            _previousContentSize = size;
        }

        private void ApplySize(RectTransform contentRT)
        {
            Vector2 size = GetContentSize(contentRT);
            _panelRT.sizeDelta = size + _padding * 2f;
            _previousContentSize = size;
        }

        private static Vector2 GetContentSize(RectTransform rt)
        {
            float w = LayoutUtility.GetPreferredWidth(rt);
            float h = LayoutUtility.GetPreferredHeight(rt);

            // Fall back to rect size when no ILayoutElement is present
            if (w <= 0f)
                w = rt.rect.width;
            if (h <= 0f)
                h = rt.rect.height;

            return new Vector2(w, h);
        }

        #endregion
    }
}
