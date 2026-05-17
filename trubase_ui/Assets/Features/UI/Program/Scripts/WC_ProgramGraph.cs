using System.Collections.Generic;
using TruOS.Features.AppData;
using TruOS.Features.DraggableWidgets;
using UnityEngine;
using UnityEngine.EventSystems;

namespace TruOS.Features.UI.Program
{
    public class WC_ProgramGraph : MonoBehaviour
    {
        [SerializeField] private WC_DragSubject _dragArea;
        [SerializeField] private RectTransform _contentArea;
        [SerializeField] private float _spacing = 8f;
        [SerializeField] private float _lerpSpeed = 12f;

        private struct NodeEntry
        {
            public IWC_ProgramNode Widget;
            public RectTransform RT;
            public float TargetY;
            public bool Animating;
        }

        private readonly List<NodeEntry> _nodes = new();
        private readonly Dictionary<ProgramNode, int> _indexByNode = new();
        private int _animatingCount;

        // Set before calling factory methods so OnNodeAdded reuses it instead of creating a new widget.
        private IWC_ProgramNode _pendingWidget;

        #region Unity Lifecycle
        private void Start()
        {
            _dragArea.OnDrop.AddListener(OnDragAreaDrop);

            var program = AppPersistentData.Program;
            program.OnNodeAdded += OnNodeAdded;
            program.OnNodeRemoved += OnNodeRemoved;
            program.OnNodesReordered += OnNodesReordered;
            program.OnNodesCleared += OnNodesCleared;

            SyncToGraph();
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

        private void OnDestroy()
        {
            if (AppPersistentData.Program)
            {
                AppPersistentData.Program.OnNodeAdded -= OnNodeAdded;
                AppPersistentData.Program.OnNodeRemoved -= OnNodeRemoved;
                AppPersistentData.Program.OnNodesReordered -= OnNodesReordered;
                AppPersistentData.Program.OnNodesCleared -= OnNodesCleared;
            }
        }
        #endregion

        #region Data Events
        private void OnNodeAdded(ProgramNode node)
        {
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

        private void OnNodeRemoved(ProgramNode node)
        {
            if (!_indexByNode.TryGetValue(node, out int idx)) return;

            ProgramNodeWidgetBuilder.Instance.ReleaseWidget(_nodes[idx].Widget);
            _nodes.RemoveAt(idx);
            _indexByNode.Remove(node);

            RebuildIndexMap(idx);
            RecalculateTargetsFrom(idx);
        }

        private void OnNodesReordered()
        {
            ReorderToMatchGraph();
        }

        private void OnNodesCleared()
        {
            for (int i = _nodes.Count - 1; i >= 0; i--)
                ProgramNodeWidgetBuilder.Instance.ReleaseWidget(_nodes[i].Widget);

            _nodes.Clear();
            _indexByNode.Clear();
            _animatingCount = 0;
        }
        #endregion

        #region Drop Handling
        private void OnDragAreaDrop(WC_DragSubject subject, PointerEventData eventData)
        {
            if (!subject.TryGetComponent(out WC_ComponentItem componentItem)) return;

            var widget = componentItem.StealWidgetReference();
            _pendingWidget = widget;

            ProgramNode node;
            if (componentItem.Type == WC_ComponentItem.ComponentType.Method)
                node = AppPersistentData.Program.AddCallMethodNode(componentItem.Method);
            else
                node = AppPersistentData.Program.AddAssignFieldNode(componentItem.Field);

            // If the factory failed, OnNodeAdded never fired, so _pendingWidget wasn't consumed.
            if (node == null && _pendingWidget != null)
            {
                ProgramNodeWidgetBuilder.Instance.ReleaseWidget(_pendingWidget);
                _pendingWidget = null;
            }
        }
        #endregion

        #region Internal
        private void SyncToGraph()
        {
            var graphNodes = AppPersistentData.Program.Graph.Nodes;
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
            var graphNodes = AppPersistentData.Program.Graph.Nodes;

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
    }
}
