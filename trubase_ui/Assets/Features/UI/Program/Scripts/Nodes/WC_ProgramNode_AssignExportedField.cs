using TruOS.Features.AppData;

namespace TruOS.Features.UI.Program
{
    public class WC_ProgramNode_AssignExportedField : WC_ProgramNode<IProgramField>
    {
        protected override void BuildWidget()
        {
            var label = ProgramNodeWidgetBuilder.Instance.Label.Get($"{Descriptor.Name} = ");
            Grid.Add(label);
            if (Descriptor.Type == TYPE_FLOAT
                || Descriptor.Type == TYPE_STRING
                || Descriptor.Type == TYPE_INT)
            {
                Grid.Add(
                    ProgramNodeWidgetBuilder.Instance.Inputfield.Get()
                );
            }
            UpdateContentParent();
        }
    }
}
