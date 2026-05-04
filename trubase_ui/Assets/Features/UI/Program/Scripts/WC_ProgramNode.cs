using System;
using System.Collections.Generic;
using TruOS.Shared.Features.AppData;
using UnityEngine;

namespace TruOS.TrubaseUI.Features.UI.Program
{
    public abstract class WC_ProgramNode<ProgramNodeT> : MonoBehaviour where ProgramNodeT : ProgramNode
    {
        protected static readonly Type TYPE_FLOAT = typeof(float);
        protected static readonly Type TYPE_INT = typeof(int);
        protected static readonly Type TYPE_STRING = typeof(string);
        protected const string STR_COMMA_SPACE = ", ";

        [Header("Program Node")]
        [SerializeField] private RectTransform _contentParent;

        #region Public Properties
        public ProgramNodeT Node { get; private set; }
        public WidgetGrid Grid { get; private set; }
        #endregion

        public void Initialize(ProgramNodeT programNode)
        {
            Node = programNode;
            Grid = new WidgetGrid(_contentParent, ProgramNodeWidgetBuilder.Instance.NodeHeight);
            BuildWidget();
        }

        /// <summary>
        /// Updates the size of the content parent based on the current widget-grid.
        /// </summary>
        protected void UpdateContentParent()
        {
            _contentParent.sizeDelta = new Vector2(Grid.Width, Grid.Height);
        }

        protected abstract void BuildWidget();

        public class WidgetGrid
        {
            public float Width
            {
                get
                {
                    if(_rows.Count == 0)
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

            public WidgetGrid(RectTransform contentParent, float rowHeight)
            {
                ContentParent = contentParent;
                RowHeight = rowHeight;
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
}