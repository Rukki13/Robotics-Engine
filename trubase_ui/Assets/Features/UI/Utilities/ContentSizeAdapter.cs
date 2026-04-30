using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TruOS.TrubaseUI.Features.UI.FloatingPanels
{
    [RequireComponent(typeof(RectTransform))]
    public class ContentSizeAdapter : UIBehaviour
    {
        #region Serialized Fields
        [Header("Adaptation")]
        [SerializeField] private bool _adapterVertically;
        [SerializeField] private bool _adapterHorizontally;

        [Header("Padding")]
        [SerializeField] private float _topPadding;
        [SerializeField] private float _bottomPadding;
        [SerializeField] private float _leftPadding;
        [SerializeField] private float _rightPadding;

        [Header("Content")]
        [SerializeField] private ContentSizeListener[] _content;
        #endregion

        private RectTransform _rect;
        private RectTransform[] _contentRects;
        private bool _recalculating;
        private static readonly Vector3[] _cornersBuffer = new Vector3[4];

        protected override void Awake()
        {
            base.Awake();
            _rect = (RectTransform)transform;

            int count = _content != null ? _content.Length : 0;
            _contentRects = new RectTransform[count];
            for (int i = 0; i < count; i++)
            {
                ContentSizeListener listener = _content[i];
                if (listener == null) continue;
                _contentRects[i] = (RectTransform)listener.transform;
                listener.OnSizeChanged += Apply;
            }
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            Apply();
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (_content == null) return;
            for (int i = 0; i < _content.Length; i++)
            {
                ContentSizeListener listener = _content[i];
                if (listener != null) listener.OnSizeChanged -= Apply;
            }
        }

        private void Apply()
        {
            if (_recalculating) return;
            if (!_adapterVertically && !_adapterHorizontally) return;

            int count = _contentRects.Length;
            if (count == 0) return;

            float minX = float.PositiveInfinity, maxX = float.NegativeInfinity;
            float minY = float.PositiveInfinity, maxY = float.NegativeInfinity;
            bool any = false;

            for (int i = 0; i < count; i++)
            {
                RectTransform rt = _contentRects[i];
                if (rt == null) continue;

                rt.GetWorldCorners(_cornersBuffer);
                for (int c = 0; c < 4; c++)
                {
                    Vector3 local = _rect.InverseTransformPoint(_cornersBuffer[c]);
                    if (local.x < minX) minX = local.x;
                    if (local.x > maxX) maxX = local.x;
                    if (local.y < minY) minY = local.y;
                    if (local.y > maxY) maxY = local.y;
                }
                any = true;
            }

            if (!any) return;

            _recalculating = true;
            try
            {
                Rect currentRect = _rect.rect;
                Vector2 sizeDelta = _rect.sizeDelta;

                if (_adapterHorizontally)
                {
                    float required = (maxX - minX) + _leftPadding + _rightPadding;
                    sizeDelta.x += required - currentRect.width;
                }
                if (_adapterVertically)
                {
                    float required = (maxY - minY) + _topPadding + _bottomPadding;
                    sizeDelta.y += required - currentRect.height;
                }
                if (_rect.sizeDelta != sizeDelta)
                {
                    _rect.sizeDelta = sizeDelta;
                    if (!CanvasUpdateRegistry.IsRebuildingLayout())
                        LayoutRebuilder.MarkLayoutForRebuild(_rect);
                }
            }
            finally
            {
                _recalculating = false;
            }
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (_content == null || _content.Length == 0) return;

            RectTransform self = (RectTransform)transform;

            float minX = float.PositiveInfinity, maxX = float.NegativeInfinity;
            float minY = float.PositiveInfinity, maxY = float.NegativeInfinity;
            bool any = false;

            for (int i = 0; i < _content.Length; i++)
            {
                ContentSizeListener listener = _content[i];
                if (listener == null) continue;
                RectTransform rt = (RectTransform)listener.transform;
                rt.GetWorldCorners(_cornersBuffer);
                for (int c = 0; c < 4; c++)
                {
                    Vector3 local = self.InverseTransformPoint(_cornersBuffer[c]);
                    if (local.x < minX) minX = local.x;
                    if (local.x > maxX) maxX = local.x;
                    if (local.y < minY) minY = local.y;
                    if (local.y > maxY) maxY = local.y;
                }
                any = true;
            }

            if (!any) return;

            Matrix4x4 prevMatrix = Gizmos.matrix;
            Color prevColor = Gizmos.color;

            Gizmos.matrix = self.localToWorldMatrix;

            Gizmos.color = Color.green;
            DrawRectGizmo(minX, minY, maxX, maxY);

            Gizmos.color = Color.yellow;
            DrawRectGizmo(minX - _leftPadding, minY - _bottomPadding, maxX + _rightPadding, maxY + _topPadding);

            Gizmos.matrix = prevMatrix;
            Gizmos.color = prevColor;
        }

        private static void DrawRectGizmo(float minX, float minY, float maxX, float maxY)
        {
            Vector3 bl = new(minX, minY, 0f);
            Vector3 br = new(maxX, minY, 0f);
            Vector3 tr = new(maxX, maxY, 0f);
            Vector3 tl = new(minX, maxY, 0f);
            Gizmos.DrawLine(bl, br);
            Gizmos.DrawLine(br, tr);
            Gizmos.DrawLine(tr, tl);
            Gizmos.DrawLine(tl, bl);
        }
#endif
    }
}
