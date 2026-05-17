using System.Reflection;
using TruOS.Features.AppData;
using TruOS.Shared.Utilities.Logging;

namespace TruOS.Features.UI.Program
{
    public class WC_ProgramNode_CallExportedMethod : WC_ProgramNode<ProgramExportedMethod>
    {
        protected override void BuildWidget()
        {
            if (Descriptor == null)
            {
                MyLogger<WC_ProgramNode_CallExportedMethod>.StaticLogError("Method descriptor is null for Call Exported Method Node");
                return;
            }
            Grid.Add(
                ProgramNodeWidgetBuilder.Instance.Label.Get($"{Descriptor.Name}(")
            );

            int i = 0;
            foreach (ParameterInfo parameter in Descriptor.Parameters)
            {
                if (i >= 1 && i < Descriptor.Parameters.Length)
                {
                    Grid.Add(
                        ProgramNodeWidgetBuilder.Instance.Label.Get(STR_COMMA_SPACE)
                    );
                }
                if (parameter.ParameterType == TYPE_FLOAT
                    || parameter.ParameterType == TYPE_INT
                    || parameter.ParameterType == TYPE_STRING)
                {
                    Grid.Add(
                        ProgramNodeWidgetBuilder.Instance.Inputfield.Get()
                    );
                }
                i++;
            }

            Grid.Add(
                ProgramNodeWidgetBuilder.Instance.Label.Get(")")
            );

            UpdateContentParent();
        }
    }
}
