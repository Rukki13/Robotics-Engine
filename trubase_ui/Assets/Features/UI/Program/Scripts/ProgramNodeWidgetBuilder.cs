using TMPro;
using TruOS.Shared.Features.AppData;
using TruOS.Shared.Features.Utilities.R3;
using UnityEngine;
using UnityEngine.Pool;

namespace TruOS.TrubaseUI.Features.UI.Program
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
        [SerializeField] private TMP_InputField inputfieldPrefab;

        #region Public Properties
        public float NodeHeight => _nodeHeight;
        public LabelTextPool Label { get; private set; }
        public DropdownPool Dropdown { get; private set; }
        public InputFieldPool Inputfield { get; private set; }
        #endregion

        protected override void Initialize()
        {
            Label = new LabelTextPool(_labelPrefab);
            Dropdown = new DropdownPool(_dropdownPrefab);
            Inputfield = new InputFieldPool(inputfieldPrefab);
            _instance = this;
        }

        public WC_ProgramNode<ProgramNodeT> GetNodeWidget<ProgramNodeT>(RectTransform parent, Vector3 anchoredPosition) where ProgramNodeT : ProgramNode
        {
            // var widget = Instantiate(_nodeWidgetPrefab, parent);
            WC_ProgramNode<ProgramNodeT> widget = null;
            widget.GetComponent<RectTransform>().anchoredPosition = anchoredPosition;
            return widget;
        }

        public abstract class WidgetPool<T> where T : MonoBehaviour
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

            protected abstract void Reset(T widget);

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
                Debug.Log($"LabelTextPool: Get '{text}' with preferred width {widget.preferredWidth}");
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

        public class InputFieldPool : WidgetPool<TMP_InputField>
        {
            public InputFieldPool(TMP_InputField prefab) : base(prefab) { }

            protected override void Reset(TMP_InputField widget)
            {
                widget.onValueChanged.RemoveAllListeners();
                widget.SetTextWithoutNotify(string.Empty);
                widget.gameObject.SetActive(false);
            }
        }
    }
}