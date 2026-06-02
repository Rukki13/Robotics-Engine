using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TruOS.UI
{
    /// <summary>
    /// Mouse-following tooltip that stays within parent boundaries.
    /// Call <see cref="Show(string)"/> to display, <see cref="Hide"/> to dismiss.
    /// </summary>
    public class WC_Tooltip : MonoBehaviour
    {
        private static WC_Tooltip _instance;

        public static WC_Tooltip Instance
        {
            get
            {
                if (!_instance)
                    _instance = FindFirstObjectByType<WC_Tooltip>();
                return _instance;
            }
        }

        [Header("References")]
        [SerializeField] private CanvasGroup _canvasGroup;
        [SerializeField] private RectTransform _rectTransform;
        [SerializeField] private TMP_Text _tooltipTextUI;
        [SerializeField] private Image _tooltipImageUI;

        [Header("Sizing")]
        [UnityEngine.Tooltip("Padding inside the tooltip (horizontal, vertical).")]
        [SerializeField] private Vector2 _contentPadding = new(12f, 8f);

        [UnityEngine.Tooltip("Maximum display size for the tooltip image. The image preserves its aspect ratio within this box.")]
        [SerializeField] private Vector2 _maxImageSize = new(220f, 160f);

        [UnityEngine.Tooltip("Vertical spacing between image and text when both are shown.")]
        [SerializeField] private float _imageTextSpacing = 6f;

        [Header("Positioning")]
        [UnityEngine.Tooltip("Offset from mouse cursor in pixels.")]
        [SerializeField] private Vector2 _mouseOffset = new(16f, 16f);

        [UnityEngine.Tooltip("Padding from parent edges in pixels.")]
        [SerializeField] private float _edgePadding = 8f;

        [Header("Animation")]
        [SerializeField] private float _fadeInDuration = 0.15f;
        [SerializeField] private float _fadeOutDuration = 0.1f;
        [SerializeField] private Ease _fadeEase = Ease.OutQuad;

#if UNITY_EDITOR
        [Header("Editor")]
        [SerializeField] private bool _previewInEditor;
#endif

        private RectTransform _parentRect;
        private string _currentTooltipText;
        private bool _isVisible;
        private Tween _fadeTween;
        private RectTransform _textRectTransform;
        private RectTransform _imageRectTransform;
        private Vector2 _latestMousePosition;
        private Sprite _currentSprite;
        private RectTransform _currentContentRect;
        private Transform _originalContentParent;
        private int _originalContentSiblingIndex;
        private Vector2 _originalContentAnchorMin;
        private Vector2 _originalContentAnchorMax;
        private Vector2 _originalContentPivot;
        private Vector2 _originalContentAnchoredPosition;
        private Vector2 _originalContentSizeDelta;
        private bool _hasStashedContent;

        #region Unity Lifecycle

        private void Awake()
        {
            _instance = this;
            _parentRect = transform.parent as RectTransform;
            _textRectTransform = _tooltipTextUI.rectTransform;
            if (_tooltipImageUI != null)
                _imageRectTransform = _tooltipImageUI.rectTransform;
            _rectTransform.pivot = Vector2.zero;
            SetupImageRectTransform();
            SetupTextRectTransform();
            HideImmediate();
        }

        private void LateUpdate()
        {
            if (_isVisible)
                UpdatePosition();
        }

        private void OnDestroy()
        {
            KillTween();
            RestoreContent();
        }

#if UNITY_EDITOR
        private string _previousText;

        private void OnValidate()
        {
            if (Application.isPlaying)
                return;

            if (_canvasGroup == null || _rectTransform == null || _tooltipTextUI == null)
                return;

            if (_textRectTransform == null)
                _textRectTransform = _tooltipTextUI.rectTransform;

            if (_imageRectTransform == null && _tooltipImageUI != null)
                _imageRectTransform = _tooltipImageUI.rectTransform;

            UnsubscribeEditorUpdate();

            if (_previewInEditor)
            {
                SubscribeEditorUpdate();
                _canvasGroup.alpha = 1f;
                RefreshLayout();
            }
            else
            {
                _canvasGroup.alpha = 0f;
            }
        }

        private void SubscribeEditorUpdate()
        {
            UnityEditor.EditorApplication.update += EditorUpdate;
            _previousText = _tooltipTextUI != null ? _tooltipTextUI.text : null;
        }

        private void UnsubscribeEditorUpdate()
        {
            UnityEditor.EditorApplication.update -= EditorUpdate;
        }

        private void EditorUpdate()
        {
            if (!_previewInEditor || Application.isPlaying)
            {
                UnsubscribeEditorUpdate();
                return;
            }

            if (_tooltipTextUI == null)
                return;

            string currentText = _tooltipTextUI.text;
            if (currentText != _previousText)
            {
                _previousText = currentText;
                RefreshLayout();
            }
        }

        private void RefreshLayout()
        {
            if (_textRectTransform == null || _rectTransform == null)
                return;

            SetupImageRectTransform();
            SetupTextRectTransform();
            ResizeToFitContent();
            LayoutRebuilder.ForceRebuildLayoutImmediate(_rectTransform);
        }
#endif

        #endregion

        #region Public Methods

        /// <summary>
        /// Shows the tooltip with the specified text.
        /// </summary>
        public void Show(string tooltipText)
        {
            RestoreContent();
            _currentTooltipText = tooltipText;
            _currentSprite = null;
            _tooltipTextUI.text = _currentTooltipText;
            SetTextVisible(true);
            ShowInternal();
        }

        /// <summary>
        /// Shows the tooltip with the specified sprite.
        /// </summary>
        public void Show(Sprite image)
        {
            RestoreContent();
            _currentTooltipText = null;
            _currentSprite = image;
            _tooltipTextUI.text = string.Empty;
            SetTextVisible(true);
            ApplyImage(image);
            ShowInternal();
        }

        /// <summary>
        /// Shows the tooltip with the specified RectTransform as content.
        /// The content is reparented under the tooltip panel while visible,
        /// then restored to its original parent when the tooltip is hidden.
        /// </summary>
        public void Show(RectTransform content)
        {
            RestoreContent();
            _currentTooltipText = null;
            _currentSprite = null;
            _tooltipTextUI.text = string.Empty;
            ApplyImage(null);
            SetTextVisible(false);
            StashContent(content);
            SetupContentRectTransform();
            ShowInternal();
        }

        /// <summary>
        /// Hides the tooltip with a fade-out animation.
        /// </summary>
        public void Hide()
        {
            if (!_isVisible)
                return;

            _isVisible = false;
            _canvasGroup.blocksRaycasts = false;
            _canvasGroup.interactable = false;
            _currentTooltipText = null;
            _currentSprite = null;
            ApplyImage(null);

            KillTween();
            _fadeTween = _canvasGroup
                .DOFade(0f, _fadeOutDuration)
                .SetEase(_fadeEase)
                .SetUpdate(true)
                .OnComplete(RestoreContent);
        }

        /// <summary>
        /// Hides the tooltip immediately without animation.
        /// </summary>
        public void HideImmediate()
        {
            _isVisible = false;
            KillTween();
            _canvasGroup.alpha = 0f;
            _canvasGroup.blocksRaycasts = false;
            _canvasGroup.interactable = false;
            RestoreContent();
        }

        #endregion

        #region Private Methods

        private void SetupTextRectTransform()
        {
            if (_textRectTransform == null)
                return;

            _textRectTransform.anchorMin = new Vector2(0f, 1f);
            _textRectTransform.anchorMax = new Vector2(0f, 1f);
            _textRectTransform.pivot = new Vector2(0f, 1f);
            _textRectTransform.anchoredPosition = new Vector2(_contentPadding.x, -_contentPadding.y);
        }

        private void SetupImageRectTransform()
        {
            if (_imageRectTransform == null)
                return;

            _imageRectTransform.anchorMin = new Vector2(0f, 1f);
            _imageRectTransform.anchorMax = new Vector2(0f, 1f);
            _imageRectTransform.pivot = new Vector2(0f, 1f);
            _imageRectTransform.anchoredPosition = new Vector2(_contentPadding.x, -_contentPadding.y);
        }

        private void SetupContentRectTransform()
        {
            if (_currentContentRect == null)
                return;

            _currentContentRect.anchorMin = new Vector2(0f, 1f);
            _currentContentRect.anchorMax = new Vector2(0f, 1f);
            _currentContentRect.pivot = new Vector2(0f, 1f);
            _currentContentRect.anchoredPosition = new Vector2(_contentPadding.x, -_contentPadding.y);
        }

        private void SetTextVisible(bool visible)
        {
            if (_tooltipTextUI == null)
                return;
            if (_tooltipTextUI.gameObject.activeSelf != visible)
                _tooltipTextUI.gameObject.SetActive(visible);
        }

        private void StashContent(RectTransform content)
        {
            if (content == null)
                return;

            _originalContentParent = content.parent;
            _originalContentSiblingIndex = content.GetSiblingIndex();
            _originalContentAnchorMin = content.anchorMin;
            _originalContentAnchorMax = content.anchorMax;
            _originalContentPivot = content.pivot;
            _originalContentAnchoredPosition = content.anchoredPosition;
            _originalContentSizeDelta = content.sizeDelta;

            content.SetParent(_rectTransform, false);
            _currentContentRect = content;
            _hasStashedContent = true;
        }

        private void RestoreContent()
        {
            if (!_hasStashedContent)
                return;

            _hasStashedContent = false;

            if (_currentContentRect != null)
            {
                if (_originalContentParent != null)
                {
                    _currentContentRect.SetParent(_originalContentParent, false);
                    _currentContentRect.SetSiblingIndex(_originalContentSiblingIndex);
                }
                _currentContentRect.anchorMin = _originalContentAnchorMin;
                _currentContentRect.anchorMax = _originalContentAnchorMax;
                _currentContentRect.pivot = _originalContentPivot;
                _currentContentRect.anchoredPosition = _originalContentAnchoredPosition;
                _currentContentRect.sizeDelta = _originalContentSizeDelta;
            }

            _currentContentRect = null;
            _originalContentParent = null;
        }

        private void ApplyImage(Sprite sprite)
        {
            if (_tooltipImageUI == null)
                return;

            bool hasSprite = sprite != null;
            _tooltipImageUI.sprite = sprite;
            if (_tooltipImageUI.gameObject.activeSelf != hasSprite)
                _tooltipImageUI.gameObject.SetActive(hasSprite);
        }

        private Vector2 ComputeImageDisplaySize(Sprite sprite)
        {
            if (sprite == null || _maxImageSize.x <= 0f || _maxImageSize.y <= 0f)
                return Vector2.zero;

            Vector2 native = sprite.rect.size;
            if (native.x <= 0f || native.y <= 0f)
                return _maxImageSize;

            float aspect = native.x / native.y;
            float width = _maxImageSize.x;
            float height = width / aspect;
            if (height > _maxImageSize.y)
            {
                height = _maxImageSize.y;
                width = height * aspect;
            }
            return new Vector2(width, height);
        }

        private void ShowInternal()
        {
            _isVisible = true;
            SetupImageRectTransform();
            SetupTextRectTransform();
            SetupContentRectTransform();
            ResizeToFitContent();
            LayoutRebuilder.ForceRebuildLayoutImmediate(_rectTransform);
            UpdatePosition();

            KillTween();
            _canvasGroup.alpha = 0f;
            _fadeTween = _canvasGroup
                .DOFade(1f, _fadeInDuration)
                .SetEase(_fadeEase)
                .SetUpdate(true);
        }

        private void ResizeToFitContent()
        {
            if (_currentContentRect != null)
            {
                Vector2 contentSize = _currentContentRect.rect.size;
                float panelWidth = contentSize.x + (_contentPadding.x * 2f);
                float panelHeight = contentSize.y + (_contentPadding.y * 2f);
                _rectTransform.sizeDelta = new Vector2(panelWidth, panelHeight);
                return;
            }

            _tooltipTextUI.ForceMeshUpdate();

            float textMaxWidth = _textRectTransform.sizeDelta.x;
            float preferredWidth = _tooltipTextUI.preferredWidth;
            float preferredHeight = _tooltipTextUI.preferredHeight;

            _textRectTransform.sizeDelta = new Vector2(textMaxWidth, preferredHeight);

            Vector2 imageSize = Vector2.zero;
            float verticalImageBlock = 0f;
            if (_currentSprite != null && _imageRectTransform != null && _tooltipImageUI != null && _tooltipImageUI.gameObject.activeSelf)
            {
                imageSize = ComputeImageDisplaySize(_currentSprite);
                _imageRectTransform.sizeDelta = imageSize;
                verticalImageBlock = imageSize.y + _imageTextSpacing;
                _textRectTransform.anchoredPosition = new Vector2(_contentPadding.x, -(_contentPadding.y + verticalImageBlock));
            }

            float contentWidth = Mathf.Max(Mathf.Min(textMaxWidth, preferredWidth), imageSize.x);
            float tPanelWidth = contentWidth + (_contentPadding.x * 2f);
            float tPanelHeight = preferredHeight + verticalImageBlock + (_contentPadding.y * 2f);
            _rectTransform.sizeDelta = new Vector2(tPanelWidth, tPanelHeight);
        }

        private void KillTween()
        {
            if (_fadeTween != null && _fadeTween.IsActive())
            {
                _fadeTween.Kill();
                _fadeTween = null;
            }
        }

        private void UpdatePosition()
        {
            if (_parentRect == null)
                return;

            Vector2 mousePos = Input.mousePosition;
            if (mousePos == _latestMousePosition)
                return;

            _latestMousePosition = mousePos;

            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _parentRect,
                mousePos,
                null,
                out Vector2 localMousePos
            );

            Vector2 tooltipPos = localMousePos + _mouseOffset;
            Vector2 tooltipSize = _rectTransform.sizeDelta;
            Vector2 parentSize = _parentRect.rect.size;
            float halfParentWidth = parentSize.x * 0.5f;
            float halfParentHeight = parentSize.y * 0.5f;

            float tooltipRight = tooltipPos.x + tooltipSize.x;
            float tooltipTop = tooltipPos.y + tooltipSize.y;

            // Flip to left side of cursor if overflowing right
            if (tooltipRight > halfParentWidth - _edgePadding)
                tooltipPos.x = localMousePos.x - tooltipSize.x - Mathf.Abs(_mouseOffset.x);

            if (tooltipPos.x < -halfParentWidth + _edgePadding)
                tooltipPos.x = -halfParentWidth + _edgePadding;

            // Flip below cursor if overflowing top
            if (tooltipTop > halfParentHeight - _edgePadding)
                tooltipPos.y = localMousePos.y - tooltipSize.y - Mathf.Abs(_mouseOffset.y);

            if (tooltipPos.y < -halfParentHeight + _edgePadding)
                tooltipPos.y = -halfParentHeight + _edgePadding;

            _rectTransform.anchoredPosition = tooltipPos;
        }

        #endregion
    }
}
