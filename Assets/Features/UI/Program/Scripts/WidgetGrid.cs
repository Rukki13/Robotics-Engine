using System.Collections.Generic;
using UnityEngine;

namespace TruOS.Features.UI.Program
{
    public class WidgetGrid
    {
        public float Width
        {
            get
            {
                if (_rows.Count == 0)
                    return 0f;
                float maxWidth = _rows[0].Width;
                for (int i = 1; i < _rows.Count; i++)
                {
                    if (_rows[i].Width > maxWidth)
                        maxWidth = _rows[i].Width;
                }
                return maxWidth;
            }
        }
        public float Height => RowHeight * _rows.Count;
        public float RowHeight { get; private set; }
        public int CursorY { get; private set; }
        private readonly List<WidgetRow> _rows = new();
        public Transform ContentParent { get; }

        public WidgetGrid(Transform contentParent)
        {
            ContentParent = contentParent;
        }

        public void Initialize(float rowHeight)
        {
            Clear();
            RowHeight = rowHeight;
            CursorY = 0;
            AddNewLine();
        }

        public void Clear()
        {
            for (int i = 0; i < _rows.Count; i++)
            {
                _rows[i].Clear();
            }
            _rows.Clear();
            CursorY = 0;
            AddNewLine();
        }

        public void Add(MonoBehaviour widget)
        {
            RectTransform widgetRT = widget.GetComponent<RectTransform>();
            widgetRT.SetParent(ContentParent, false);
            _rows[CursorY].Add(widgetRT);
        }

        public void AddNewLine()
        {
            _rows.Add(new WidgetRow(-_rows.Count * RowHeight, RowHeight));
            CursorY = _rows.Count - 1;
        }

        private class WidgetRow
        {
            private readonly List<RectTransform> _content = new();
            private readonly float _rowHeight;
            public float Width { get; private set; }
            public float AnchoredY { get; }

            public WidgetRow(float anchoredY, float rowHeight)
            {
                AnchoredY = anchoredY;
                Width = 0f;
                _rowHeight = rowHeight;
            }

            public void Clear()
            {
                for (int i = 0; i < _content.Count; i++)
                {
                    if (_content[i])
                        UnityEngine.Object.DestroyImmediate(_content[i].gameObject);
                }
                _content.Clear();
                Width = 0f;
            }

            public void Add(RectTransform widgetRT)
            {
                widgetRT.pivot = new(0f, 0.5f);
                widgetRT.anchorMin = new(0f, 1f);
                widgetRT.anchorMax = new(0f, 1f);
                widgetRT.anchoredPosition = new(Width, AnchoredY - (_rowHeight * 0.5f));
                Width += widgetRT.rect.width;
                _content.Add(widgetRT);
            }
        }
    }
}
