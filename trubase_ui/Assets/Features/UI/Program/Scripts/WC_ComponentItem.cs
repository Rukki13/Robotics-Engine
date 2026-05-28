using System.Linq;
using DG.Tweening;
using TMPro;
using TruOS.Features.AppData;
using TruOS.Features.Audio;
using TruOS.Features.DraggableWidgets;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace TruOS.Features.UI.Program
{
    public class WC_ComponentItem : MonoBehaviour
    {
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private WC_DragSubject _dragSubject;
        [SerializeField] private CanvasGroup _canvasGroup;

        public ProgramExportedMethod Method { get; private set; }
        public IProgramField Field { get; private set; }
        public ComponentType Type { get; private set; }

        private MonoBehaviour _programNodeWidget;
        private RectTransform _previewNodeRT;
        private bool _isDragging;

        private const float ANIMATION_DURATION = 0.07f;

        void Awake()
        {
            _dragSubject.OnDragBegin.AddListener(OnBeginDrag);
            _dragSubject.OnDragEnd.AddListener(OnEndDrag);
            _dragSubject.OnEnteredArea.AddListener((area, _) =>
            {
                if (!area.TryGetComponent(out WC_ProgramGraph _)) return;
                transform.DOKill();
                transform.DOScale(Vector3.zero, ANIMATION_DURATION).SetEase(Ease.Linear);
                if (_previewNodeRT != null)
                {
                    _previewNodeRT.DOKill();
                    _previewNodeRT.DOScale(Vector3.one, ANIMATION_DURATION * 1.4f).SetEase(Ease.Linear);
                }
            });
            _dragSubject.OnExitedArea.AddListener((area, _) =>
            {
                if (!area.TryGetComponent(out WC_ProgramGraph _)) return;
                transform.DOKill();
                transform.DOScale(Vector3.one, ANIMATION_DURATION).SetEase(Ease.Linear);
                if (_previewNodeRT != null)
                {
                    _previewNodeRT.DOKill();
                    _previewNodeRT.DOScale(Vector3.zero, ANIMATION_DURATION * 0.6f).SetEase(Ease.Linear);
                }
            });
        }

        void Update()
        {
            if (_isDragging && _previewNodeRT != null)
            {
                _previewNodeRT.position = Pointer.current.position.ReadValue();
            }
        }

        private void OnBeginDrag(PointerEventData pointerEventData)
        {
            _isDragging = true;
            SpawnPreviewNode();
            transform.DOKill();
            transform.DOScale(Vector3.one * 1.05f, ANIMATION_DURATION * 0.6f).SetEase(Ease.OutBack);
        }

        private void OnEndDrag(PointerEventData _)
        {
            _isDragging = false;
            transform.DOKill();
            transform.localScale = Vector3.one;
            ReleasePreviewNode();
        }

        private void SpawnPreviewNode()
        {
            AudioManager.PlayButton(AudioManager.ButtonAudioType.Scifi);
            var builder = ProgramNodeWidgetBuilder.Instance;
            if (builder == null) return;

            if (Type == ComponentType.Method)
                _programNodeWidget = builder.GetWidget(Method);
            else if (Type == ComponentType.Field)
                _programNodeWidget = builder.GetWidget(Field);

            if (_programNodeWidget == null) return;

            var canvasRT = DraggableWidgetManager.Instance.CanvasRT;
            _previewNodeRT = _programNodeWidget.GetComponent<RectTransform>();
            _previewNodeRT.SetParent(canvasRT, false);
            _previewNodeRT.localScale = Vector3.zero;
        }

        private void ReleasePreviewNode()
        {
            if (!_programNodeWidget) return;

            _previewNodeRT.DOKill();
            _previewNodeRT.localScale = Vector3.one;
            _previewNodeRT.rotation = Quaternion.identity;

            if (!_dragSubject.IsInCompatibleArea && ProgramNodeWidgetBuilder.Instance)
            {
                ProgramNodeWidgetBuilder.Instance.ReleaseWidget(_programNodeWidget as IWC_ProgramNode);
                _programNodeWidget = null;
                _previewNodeRT = null;
            }
        }

        public IWC_ProgramNode StealWidgetReference()
        {
            IWC_ProgramNode widget = _programNodeWidget as IWC_ProgramNode;
            _programNodeWidget = null;
            _previewNodeRT = null;
            return widget;
        }

        public void Initialize(ProgramExportedMethod method)
        {
            Method = method;
            Field = null;
            Type = ComponentType.Method;
            string parameters = string.Join(", ", method.MethodInfo.GetParameters().Select(p => p.Name));
            _titleText.text = method.ReturnType == typeof(void)
                ? $"{method.Name}({parameters})"
                : $"{method.Name}({parameters}): {method.ReturnType.Name}";
        }

        public void Initialize(ProgramExportedField exportedField)
        {
            Field = ProgramFieldFactory.Create(exportedField);
            Method = null;
            Type = ComponentType.Field;
            _titleText.text = $"{exportedField.Name}: {exportedField.Type.Name}";
        }

        public enum ComponentType
        {
            Method,
            Field
        }
    }
}
