using TruOS.Shared.Features.AppData;
using TruOS.Shared.Utilities.Logging;
using UnityEngine;

namespace TruOS.TrubaseUI.Features.UI.Program
{
    public class WC_ProgramNode_AssignExportedField : WC_ProgramNode<ProgramNode_AssignField>
    {
        protected override void BuildWidget()
        {
            var label = ProgramNodeWidgetBuilder.Instance.Label.Get($"{Node.Field.Name} = ");
            Grid.Add(label);
            if (Node.Field.Type == TYPE_FLOAT)
            {
                Grid.Add(
                    ProgramNodeWidgetBuilder.Instance.Inputfield.Get()
                );
            }
            else if (Node.Field.Type == TYPE_STRING)
            {
                Grid.Add(
                    ProgramNodeWidgetBuilder.Instance.Inputfield.Get()
                );
            }
            else if (Node.Field.Type == TYPE_INT)
            {
                Grid.Add(
                    ProgramNodeWidgetBuilder.Instance.Inputfield.Get()
                );
            }
            UpdateContentParent();
        }
    }
}