using TMPro;
using TruOS.Features.AppData;
using TruOS.Features.Features.Utilities.R3;
using UnityEngine;
using UnityEngine.Pool;

namespace TruOS.Features.UI.Program
{
    public class ProgramNodeWidgetBuilder : MonoBehaviourR3
    {
        private static ProgramNodeWidgetBuilder _instance;
        public static ProgramNodeWidgetBuilder Instance
        {
            get
            {
                if (!_instance)
                    _instance = FindFirstObjectByType<ProgramNodeWidgetBuilder>();
                return _instance;
            }
        }

        [Header("Widget Settings")]
        [SerializeField] private float _nodeHeight = 40f;

        [Header("Widget Prefabs")]
        [SerializeField] private TMP_Text _labelPrefab;
        [SerializeField] private TMP_Dropdown _dropdownPrefab;
        [SerializeField] private WC_InputSource_Inputfield inputfieldPrefab;

        [Header("Node Widget Prefabs")]
        [SerializeField] private WC_ProgramNode_CallMethod _callMethodNodePrefab;
        [SerializeField] private WC_ProgramNode_AssignField _assignFieldNodePrefab;
        [SerializeField] private WC_ProgramNode_If _ifNodePrefab;

        #region Public Properties
        public float NodeHeight => _nodeHeight;
        public LabelTextPool Label { get; private set; }
        public DropdownPool Dropdown { get; private set; }
        public WidgetPool<WC_InputSource_Inputfield> Inputfield { get; private set; }
        #endregion

        #region Private Fields
        private ObjectPool<WC_ProgramNode_CallMethod> _callMethodNodePool;
        private ObjectPool<WC_ProgramNode_AssignField> _assignFieldNodePool;
        private ObjectPool<WC_ProgramNode_If> _ifNodePool;
        #endregion

        protected override void Initialize()
        {
            Label = new LabelTextPool(_labelPrefab);
            Dropdown = new DropdownPool(_dropdownPrefab);
            Inputfield = new WidgetPool<WC_InputSource_Inputfield>(inputfieldPrefab);
            _instance = this;

            _callMethodNodePool = new ObjectPool<WC_ProgramNode_CallMethod>(
                createFunc: () => Instantiate(_callMethodNodePrefab),
                actionOnGet: null,
                actionOnRelease: w => { w.transform.localScale = Vector3.one; w.gameObject.SetActive(false); },
                actionOnDestroy: w => Destroy(w.gameObject)
            );
            _assignFieldNodePool = new ObjectPool<WC_ProgramNode_AssignField>(
                createFunc: () => Instantiate(_assignFieldNodePrefab),
                actionOnGet: null,
                actionOnRelease: w => { w.transform.localScale = Vector3.one; w.gameObject.SetActive(false); },
                actionOnDestroy: w => Destroy(w.gameObject)
            );
            _ifNodePool = new ObjectPool<WC_ProgramNode_If>(
                createFunc: () => Instantiate(_ifNodePrefab),
                actionOnGet: null,
                actionOnRelease: w => { w.transform.localScale = Vector3.one; w.gameObject.SetActive(false); },
                actionOnDestroy: w => Destroy(w.gameObject)
            );
        }

        public WC_ProgramNode GetWidget(ProgramNode node)
        {
            if (node is ProgramNode_CallMethod callMethodNode)
                return GetWidget(callMethodNode.ExportedMethod);
            else if (node is ProgramNode_If ifNode)
                return GetWidget(ifNode);
            else if (node is ProgramNode_AssignField assignFieldNode)
                return GetWidget(assignFieldNode.Field);
            return null;
        }

        public WC_ProgramNode_CallMethod GetWidget(ProgramExportedMethod exportedMethod)
        {
            WC_ProgramNode_CallMethod widget = _callMethodNodePool.Get();
            widget.BindVisualsOnly(exportedMethod);
            widget.gameObject.SetActive(true);
            return widget;
        }

        public WC_ProgramNode_AssignField GetWidget(IProgramField field)
        {
            WC_ProgramNode_AssignField widget = _assignFieldNodePool.Get();
            widget.BindVisualsOnly(field);
            widget.gameObject.SetActive(true);
            return widget;
        }

        public WC_ProgramNode_If GetWidget(ProgramNode_If ifNode)
        {
            var widget = _ifNodePool.Get();
            widget.Bind(ifNode);
            widget.gameObject.SetActive(true);
            return widget;
        }

        public void ReleaseWidget(WC_ProgramNode_CallMethod widget) => _callMethodNodePool.Release(widget);
        public void ReleaseWidget(WC_ProgramNode_AssignField widget) => _assignFieldNodePool.Release(widget);
        public void ReleaseWidget(WC_ProgramNode_If widget) => _ifNodePool.Release(widget);
        public void ReleaseWidget(WC_ProgramNode widget)
        {
            if (widget is WC_ProgramNode_CallMethod call)
                ReleaseWidget(call);
            else if (widget is WC_ProgramNode_If ifWidget)
                ReleaseWidget(ifWidget);
            else if (widget is WC_ProgramNode_AssignField field)
                ReleaseWidget(field);
        }

        public class WidgetPool<T> where T : MonoBehaviour
        {
            private readonly ObjectPool<T> _pool;
            private readonly T _prefab;

            public WidgetPool(T prefab)
            {
                _prefab = prefab;
                _pool = new ObjectPool<T>(
                    createFunc: Instantiate,
                    actionOnGet: Reset,
                    actionOnRelease: Reset,
                    actionOnDestroy: Destroy
                );
            }

            public T Get()
            {
                var widget = _pool.Get();
                widget.gameObject.SetActive(true);
                return widget;
            }

            public void Release(T widget) => _pool.Release(widget);

            protected virtual void Reset(T widget)
            {
                if (widget is WC_InputSource)
                {
                    (widget as WC_InputSource).Reset();
                }
                widget.gameObject.SetActive(false);
            }

            private T Instantiate()
            {
                T instance = Object.Instantiate(_prefab);
                instance.gameObject.SetActive(false);
                return instance;
            }

            private void Destroy(T widget)
            {
                Reset(widget);
                Object.Destroy(widget.gameObject);
            }
        }

        public class LabelTextPool : WidgetPool<TMP_Text>
        {
            public LabelTextPool(TMP_Text prefab) : base(prefab) { }

            public TMP_Text Get(string text)
            {
                TMP_Text widget = base.Get();
                widget.text = text;
                RectTransform widgetRT = widget.GetComponent<RectTransform>();
                widgetRT.sizeDelta = new Vector2(widget.preferredWidth, widgetRT.sizeDelta.y);
                widget.gameObject.SetActive(true);
                return widget;
            }

            protected override void Reset(TMP_Text widget)
            {
                widget.text = string.Empty;
                widget.gameObject.SetActive(false);
            }
        }

        public class DropdownPool : WidgetPool<TMP_Dropdown>
        {
            public DropdownPool(TMP_Dropdown prefab) : base(prefab) { }

            protected override void Reset(TMP_Dropdown widget)
            {
                widget.onValueChanged.RemoveAllListeners();
                widget.SetValueWithoutNotify(0);
                widget.options.Clear();
                widget.gameObject.SetActive(false);
            }
        }
    }
}
