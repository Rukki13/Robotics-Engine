using TruOS.Features.AppData;
using TruOS.Features.Utilities.Logging;

namespace TruOS.Features.UI.Program
{
    public class WC_ProgramNode_AssignField : WC_ProgramNode
    {
        private ProgramNode_AssignField AssignFieldNode => Node != null ? Node as ProgramNode_AssignField : null;
        private IProgramField _field = null;

        public void BindVisualsOnly(IProgramField field)
        {
            EnsureSetup();
            _field = field;
            BuildWidget();
        }

        protected override void Setup()
        {
        }

        protected override void BuildWidgetInternal()
        {
            if (AssignFieldNode == null)
            {
                MyLogger<WC_ProgramNode_AssignField>.StaticLogError("Cannot Build Widget: 'ProgramNode_AssignField' is null");
                return;
            }

            IProgramField exportedField = _field ?? AssignFieldNode.Field;
            var label = ProgramNodeWidgetBuilder.Instance.Label.Get($"{exportedField?.Name} = ");
            Grid.Add(label);
            if (exportedField?.Type == TYPE_FLOAT
                || exportedField?.Type == TYPE_STRING
                || exportedField?.Type == TYPE_INT)
            {
                Grid.Add(
                    ProgramNodeWidgetBuilder.Instance.Inputfield.Get()
                );
            }
            UpdateContentParent();
        }
    }
}
