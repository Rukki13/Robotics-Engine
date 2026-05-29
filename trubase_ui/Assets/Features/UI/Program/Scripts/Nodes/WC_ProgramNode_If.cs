using System.Collections.Generic;
using TMPro;
using TruOS.Features.AppData;
using TruOS.Features.DraggableWidgets;
using UnityEngine;
using UnityEngine.EventSystems;

namespace TruOS.Features.UI.Program
{
    public class WC_ProgramNode_If : WC_ProgramNode
    {
        private static readonly List<TMP_Dropdown.OptionData> OperatorOptions = new()
        {
            new("=="),
            new("!="),
            new(">"),
            new("<"),
            new(">="),
            new("<=")
        };

        [Header("Slots")]
        [SerializeField] private WC_DragSubject _leftSlot;
        [SerializeField] private TMP_Text _leftLabel;
        [SerializeField] private WC_DragSubject _rightSlot;
        [SerializeField] private TMP_Text _rightLabel;

        [Header("Operator")]
        [SerializeField] private TMP_Dropdown _operatorDropdown;

        private ProgramNode_If IfNode => Node as ProgramNode_If;

        protected override void Setup()
        {
            // UI
            _leftLabel.text = "...";
            _rightLabel.text = "...";
            _operatorDropdown.ClearOptions();
            _operatorDropdown.AddOptions(OperatorOptions);
            _operatorDropdown.SetValueWithoutNotify(0);
            // Events
            _leftSlot.OnDrop.AddListener(UI_OnLeftSlotDrop);
            _rightSlot.OnDrop.AddListener(UI_OnRightSlotDrop);
            _operatorDropdown.onValueChanged.AddListener(UI_OnOperatorChanged);
        }

        protected override void BuildWidgetInternal()
        {
            throw new System.NotImplementedException();
        }

        void OnDestroy()
        {
            // Unsubscribe from events
            _leftSlot.OnDrop.RemoveListener(UI_OnLeftSlotDrop);
            _rightSlot.OnDrop.RemoveListener(UI_OnRightSlotDrop);
            _operatorDropdown.onValueChanged.RemoveListener(UI_OnOperatorChanged);
        }

        #region Event Handlers
        private void UI_OnOperatorChanged(int index)
        {
            if (IfNode != null)
                IfNode.Operator = (ComparisonOperator)index;
        }

        private void UI_OnLeftSlotDrop(WC_DragSubject dragged, PointerEventData eventData)
        {
            var source = TryCreateValueSource(dragged);
            if (source == null) return;
            if (IfNode != null)
                IfNode.Left = source;
            _leftLabel.text = source.DisplayName;
        }

        private void UI_OnRightSlotDrop(WC_DragSubject dragged, PointerEventData eventData)
        {
            var source = TryCreateValueSource(dragged);
            if (source == null) return;
            if (IfNode != null)
                IfNode.Right = source;
            _rightLabel.text = source.DisplayName;
        }
        #endregion

        private static IProgramValueSource TryCreateValueSource(WC_DragSubject dragged)
        {
            if (!dragged.TryGetComponent(out WC_ComponentItem item))
                return null;

            if (item.Type == WC_ComponentItem.ComponentType.Field && item.Field != null)
                return new ProgramFieldValueSource(item.Field);

            if (item.Type == WC_ComponentItem.ComponentType.Method
                && item.Method != null
                && ProgramMethodValueSource.HasReturnValue(item.Method))
                return new ProgramMethodValueSource(item.Method);

            return null;
        }
    }
}
