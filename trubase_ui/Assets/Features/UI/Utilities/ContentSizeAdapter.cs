using System.Collections.Generic;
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
        [SerializeField] private List<ContentSizeListener> _content;
        #endregion

        private RectTransform _rect;
        private bool _recalculating;
        private static readonly Vector3[] _cornersBuffer = new Vector3[4];

        #region Unity Lifecycle
        protected override void Awake()
        {
            base.Awake();
            _content ??= new();
            _rect = (RectTransform)transform;

            int count = _content != null ? _content.Count : 0;
            for (int i = 0; i < count; i++)
            {
                _content[i].OnSizeChanged += Apply;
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
            for (int i = 0; i < _content.Count; i++)
            {
                ContentSizeListener listener = _content[i];
                if (listener != null) listener.OnSizeChanged -= Apply;
            }
        }
        #endregion

        #region Public Methods
        public void AddToContent(ContentSizeListener listener)
        {
            if (!listener) return;
            if (_content.Contains(listener)) return;

            _content.Add(listener);
            listener.OnSizeChanged += Apply;
        }

        public void RemoveFromContent(ContentSizeListener listener)
        {
            if (!listener) return;

            _content.Remove(listener);
            listener.OnSizeChanged -= Apply;
        }

        public void RemoveAllContent()
        {
            for (int i = 0; i < _content.Count; i++)
            {
                ContentSizeListener listener = _content[i];
                if (listener != null) listener.OnSizeChanged -= Apply;
            }
            _content.Clear();
        }
        #endregion

        #region Private Methods
        private void Apply()
        {
            if (_recalculating) return;
            if (!_adapterVertically && !_adapterHorizontally) return;

            int count = _content.Count;
            if (count == 0) return;

            float minX = float.PositiveInfinity, maxX = float.NegativeInfinity;
            float minY = float.PositiveInfinity, maxY = float.NegativeInfinity;
            bool any = false;

            for (int i = 0; i < count; i++)
            {
                RectTransform rt = _content[i].RectTransform;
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
        #endregion

        #region Editor
#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (_content == null || _content.Count == 0) return;

            RectTransform self = (RectTransform)transform;

            float minX = float.PositiveInfinity, maxX = float.NegativeInfinity;
            float minY = float.PositiveInfinity, maxY = float.NegativeInfinity;
            bool any = false;

            for (int i = 0; i < _content.Count; i++)
            {
                ContentSizeListener listener = _content[i];
                if (listener == null) continue;
                listener.RectTransform.GetWorldCorners(_cornersBuffer);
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
        #endregion
    }
}
