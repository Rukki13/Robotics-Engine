using System.Collections.Generic;
using TruOS.Features.AppData;
using TruOS.Features.DraggableWidgets;
using TruOS.Shared.Features.Utilities.R3;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace TruOS.Features.UI.Program
{
    public class WC_ProgramGraph : MonoBehaviourR3
    {
        [SerializeField] private WC_DragSubject _dragArea;
        [SerializeField] private RectTransform _contentArea;
        [SerializeField] private Button _saveButton;
        [SerializeField] private float _spacing = 8f;
        [SerializeField] private float _lerpSpeed = 12f;

        #region Private Fields
        private ProgramSave _programSheet;
        private readonly List<NodeEntry> _nodes = new();
        private readonly Dictionary<ProgramNode, int> _indexByNode = new();
        private int _animatingCount;
        private IWC_ProgramNode _pendingWidget;
        private int _dragFromIndex = -1;
        private int _dragInsertIndex = -1;
        private float _draggedNodeHeight;
        #endregion

        #region Unity Lifecycle
        protected override void Initialize()
        {
            _dragArea.OnDrop.AddListener(OnDragAreaDrop);
            _saveButton.onClick.AddListener(UI_SaveAllPrograms);

            Subscribe(AppPersistentData.Program.OnNodeAdded, e => OnNodeAdded(e.program, e.node));
            Subscribe(AppPersistentData.Program.OnNodeRemoved, e => OnNodeRemoved(e.program, e.node));
            Subscribe(AppPersistentData.Program.OnNodesReordered, OnNodesReordered);
            Subscribe(AppPersistentData.Program.OnNodesCleared, OnNodesCleared);

            DraggableWidgetManager.Instance.OnDragStarted += OnNodeDragStarted;
            DraggableWidgetManager.Instance.OnDragUpdated += OnNodeDragUpdated;
            DraggableWidgetManager.Instance.OnDragEnded += OnNodeDragEnded;
        }

        private void Update()
        {
            if (_animatingCount == 0) return;

            float step = Time.deltaTime * _lerpSpeed;
            _animatingCount = 0;

            for (int i = 0; i < _nodes.Count; i++)
            {
                NodeEntry entry = _nodes[i];
                if (!entry.Animating) continue;

                float current = entry.RT.anchoredPosition.y;
                float remaining = entry.TargetY - current;

                if (Mathf.Abs(remaining) < 0.5f)
                {
                    entry.RT.anchoredPosition = new Vector2(entry.RT.anchoredPosition.x, entry.TargetY);
                    entry.Animating = false;
                }
                else
                {
                    entry.RT.anchoredPosition = new Vector2(
                        entry.RT.anchoredPosition.x,
                        Mathf.Lerp(current, entry.TargetY, step)
                    );
                    _animatingCount++;
                }

                _nodes[i] = entry;
            }
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            _programSheet = null;
            if (DraggableWidgetManager.Instance != null)
            {
                DraggableWidgetManager.Instance.OnDragStarted -= OnNodeDragStarted;
                DraggableWidgetManager.Instance.OnDragUpdated -= OnNodeDragUpdated;
                DraggableWidgetManager.Instance.OnDragEnded -= OnNodeDragEnded;
            }
        }
        #endregion

        #region Public Methods
        public void Initialize(ProgramSave programSheet)
        {
            _programSheet = programSheet;
            ResetGraphWidget();
            SyncToGraph();
        }
        #endregion

        #region Data Events
        private void OnNodeAdded(ProgramSave programSheet, ProgramNode node)
        {
            if (programSheet != _programSheet) return;
            if (node == null || _indexByNode.ContainsKey(node)) return;

            IWC_ProgramNode widget;
            if (_pendingWidget != null)
            {
                widget = _pendingWidget;
                _pendingWidget = null;
            }
            else
            {
                widget = ProgramNodeWidgetBuilder.Instance.GetWidget(node);
            }

            widget.Bind(node);
            AdoptWidget(widget, animate: true);
        }

        private void OnNodeRemoved(ProgramSave programSheet, ProgramNode node)
        {
            if (programSheet != _programSheet) return;
            if (!_indexByNode.TryGetValue(node, out int idx)) return;

            ProgramNodeWidgetBuilder.Instance.ReleaseWidget(_nodes[idx].Widget);
            _nodes.RemoveAt(idx);
            _indexByNode.Remove(node);

            RebuildIndexMap(idx);
            RecalculateTargetsFrom(idx);
        }

        private void OnNodesReordered(ProgramSave programSheet)
        {
            if (programSheet != _programSheet) return;
            ReorderToMatchGraph();
        }

        private void OnNodesCleared(ProgramSave programSheet)
        {
            if (programSheet != _programSheet) return;
            ResetGraphWidget();
        }
        #endregion

        #region Drop Handling
        private void OnDragAreaDrop(WC_DragSubject subject, PointerEventData eventData)
        {
            if(_programSheet == null) return;
            if (!subject.TryGetComponent(out WC_ComponentItem componentItem)) return;

            var widget = componentItem.StealWidgetReference();
            _pendingWidget = widget;

            ProgramNode node;
            if (componentItem.Type == WC_ComponentItem.ComponentType.Method)
                node = _programSheet.AddCallMethodNode(componentItem.Method);
            else
                node = _programSheet.AddAssignFieldNode(componentItem.Field);

            if (node == null && _pendingWidget != null)
            {
                ProgramNodeWidgetBuilder.Instance.ReleaseWidget(_pendingWidget);
                _pendingWidget = null;
            }
        }
        #endregion

        #region Private Methods
        private void UI_SaveAllPrograms()
        {
            AppPersistentData.Program.SaveAllPrograms();
        }

        private void ResetGraphWidget()
        {
            for (int i = _nodes.Count - 1; i >= 0; i--)
                ProgramNodeWidgetBuilder.Instance.ReleaseWidget(_nodes[i].Widget);

            _nodes.Clear();
            _indexByNode.Clear();
            _animatingCount = 0;
        }

        private void SyncToGraph()
        {
            var graphNodes = _programSheet.ProgramGraph.Nodes;
            for (int i = 0; i < graphNodes.Count; i++)
            {
                if (_indexByNode.ContainsKey(graphNodes[i])) continue;
                var widget = ProgramNodeWidgetBuilder.Instance.GetWidget(graphNodes[i]);
                widget.Bind(graphNodes[i]);
                AdoptWidget(widget, animate: false);
            }
        }

        private void AdoptWidget(IWC_ProgramNode widget, bool animate)
        {
            var rt = ((MonoBehaviour)widget).GetComponent<RectTransform>();
            rt.SetParent(_contentArea, false);
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);

            float targetY = NextTargetY();

            if (animate)
            {
                rt.anchoredPosition = new Vector2(0f, targetY - rt.rect.height);
                _animatingCount++;
            }
            else
            {
                rt.anchoredPosition = new Vector2(0f, targetY);
            }

            _indexByNode[widget.Node] = _nodes.Count;
            _nodes.Add(new NodeEntry
            {
                Widget = widget,
                RT = rt,
                TargetY = targetY,
                Animating = animate
            });
        }

        private void ReorderToMatchGraph()
        {
            var graphNodes = _programSheet.ProgramGraph.Nodes;

            for (int i = 0; i < graphNodes.Count; i++)
            {
                if (_indexByNode.TryGetValue(graphNodes[i], out int currentIdx) && currentIdx != i)
                {
                    var entry = _nodes[currentIdx];
                    _nodes.RemoveAt(currentIdx);
                    _nodes.Insert(i, entry);
                    RebuildIndexMap(Mathf.Min(currentIdx, i));
                }
            }

            RecalculateTargetsFrom(0);
        }

        private void RebuildIndexMap(int fromIndex)
        {
            for (int i = fromIndex; i < _nodes.Count; i++)
                _indexByNode[_nodes[i].Widget.Node] = i;
        }

        private void RecalculateTargetsFrom(int fromIndex)
        {
            float y = fromIndex == 0
                ? 0f
                : _nodes[fromIndex - 1].TargetY - _nodes[fromIndex - 1].RT.rect.height - _spacing;

            for (int i = fromIndex; i < _nodes.Count; i++)
            {
                NodeEntry entry = _nodes[i];
                if (entry.TargetY != y)
                {
                    entry.TargetY = y;
                    if (!entry.Animating)
                    {
                        entry.Animating = true;
                        _animatingCount++;
                    }
                    _nodes[i] = entry;
                }
                y -= entry.RT.rect.height + _spacing;
            }
        }

        private float NextTargetY()
        {
            if (_nodes.Count == 0) return 0f;
            NodeEntry last = _nodes[^1];
            return last.TargetY - last.RT.rect.height - _spacing;
        }
        #endregion

        #region Node Reorder
        private void OnNodeDragStarted(WC_DragSubject subject, PointerEventData eventData)
        {
            int idx = FindNodeIndexBySubject(subject);
            if (idx < 0) return;

            _dragFromIndex = idx;
            _dragInsertIndex = idx;
            _draggedNodeHeight = _nodes[idx].RT.rect.height;
            HideDragPlaceholder();
            RecalculateTargetsWithGap();
        }

        private void OnNodeDragUpdated(WC_DragSubject subject, PointerEventData eventData)
        {
            if (_dragFromIndex < 0) return;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _contentArea, eventData.position, eventData.pressEventCamera, out var localPoint))
                return;

            int insertIndex = CalculateInsertIndex(localPoint.y);
            if (insertIndex != _dragInsertIndex)
            {
                _dragInsertIndex = insertIndex;
                RecalculateTargetsWithGap();
            }
        }

        private void OnNodeDragEnded(WC_DragSubject subject, PointerEventData eventData)
        {
            if (_dragFromIndex < 0) return;

            int from = _dragFromIndex;
            int to = _dragInsertIndex;
            NodeEntry entry = _nodes[from];

            float insertY = CalculateSlotY(to);
            entry.RT.SetParent(_contentArea, false);
            entry.RT.anchoredPosition = new Vector2(0f, insertY);

            _dragFromIndex = -1;
            _dragInsertIndex = -1;

            if (from != to)
                _programSheet.MoveNode(from, to);
            else
                RecalculateTargetsFrom(0);
        }

        private int FindNodeIndexBySubject(WC_DragSubject subject)
        {
            var subjectTransform = subject.transform;
            for (int i = 0; i < _nodes.Count; i++)
            {
                if (_nodes[i].RT && subjectTransform.IsChildOf(_nodes[i].RT))
                    return i;
            }
            return -1;
        }

        private int CalculateInsertIndex(float localY)
        {
            float y = 0f;
            int slot = 0;

            for (int i = 0; i < _nodes.Count; i++)
            {
                if (i == _dragFromIndex) continue;

                float nodeHeight = _nodes[i].RT.rect.height;
                float nodeMidY = y - nodeHeight * 0.5f;

                if (localY > nodeMidY)
                    return slot;

                y -= nodeHeight + _spacing;
                slot++;
            }

            return slot;
        }

        private float CalculateSlotY(int insertIndex)
        {
            float y = 0f;
            int slot = 0;

            for (int i = 0; i < _nodes.Count; i++)
            {
                if (i == _dragFromIndex) continue;
                if (slot == insertIndex) return y;
                y -= _nodes[i].RT.rect.height + _spacing;
                slot++;
            }

            return y;
        }

        private void RecalculateTargetsWithGap()
        {
            float y = 0f;
            int slot = 0;

            for (int i = 0; i < _nodes.Count; i++)
            {
                if (i == _dragFromIndex)
                {
                    NodeEntry dragEntry = _nodes[i];
                    dragEntry.Animating = false;
                    _nodes[i] = dragEntry;
                    continue;
                }

                if (slot == _dragInsertIndex)
                    y -= _draggedNodeHeight + _spacing;

                NodeEntry entry = _nodes[i];
                if (entry.TargetY != y)
                {
                    entry.TargetY = y;
                    if (!entry.Animating)
                    {
                        entry.Animating = true;
                        _animatingCount++;
                    }
                    _nodes[i] = entry;
                }
                y -= entry.RT.rect.height + _spacing;
                slot++;
            }
        }

        private void HideDragPlaceholder()
        {
            for (int i = 0; i < _contentArea.childCount; i++)
            {
                var child = _contentArea.GetChild(i);
                if (!child.gameObject.activeSelf) continue;

                bool isNode = false;
                for (int j = 0; j < _nodes.Count; j++)
                {
                    if ((Transform)_nodes[j].RT == child)
                    {
                        isNode = true;
                        break;
                    }
                }

                if (!isNode)
                {
                    child.gameObject.SetActive(false);
                    break;
                }
            }
        }
        #endregion

        #region Types
        private struct NodeEntry
        {
            public IWC_ProgramNode Widget;
            public RectTransform RT;
            public float TargetY;
            public bool Animating;
        }
        #endregion
    }
}
