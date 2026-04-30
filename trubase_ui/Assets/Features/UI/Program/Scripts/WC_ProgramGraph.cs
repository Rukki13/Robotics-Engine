using TruOS.Shared.Features.AppData;
using TruOS.TrubaseUI.Features.DraggableWidgets;
using UnityEngine;
using UnityEngine.EventSystems;

namespace TruOS.TrubaseUI.Features.UI.Program
{
    public class WC_ProgramGraph : MonoBehaviour
    {
        [SerializeField] private WC_DragSubject _dragArea;
        
        void Awake()
        {
            _dragArea.OnDrop.AddListener(OnDragAreaDrop);
            // AppPersistentData.Program.OnProgramFieldAdded += ;
        }

        private void OnDragAreaDrop(WC_DragSubject subject, PointerEventData eventData)
        {
            if(subject.TryGetComponent(out WC_ComponentItem componentItem))
            {
                // AppPersistentData.Program.AddProgramField(componentItem);
            }
        }
    }
}