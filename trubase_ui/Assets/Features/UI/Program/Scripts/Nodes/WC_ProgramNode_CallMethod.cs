using System.Collections.Generic;
using System.Reflection;
using TruOS.Features.AppData;
using TruOS.Shared.Utilities.Logging;

namespace TruOS.Features.UI.Program
{
    public class WC_ProgramNode_CallMethod : WC_ProgramNode<ProgramExportedMethod>
    {
        /// <summary>
        /// Input sources for the method arguments, ordered according to the method's parameter list.
        /// </summary>
        private List<WC_InputSource> _argInputs;

        protected override void BuildWidget()
        {
            if (Descriptor == null)
            {
                MyLogger<WC_ProgramNode_CallMethod>.StaticLogError("Method descriptor is null for Call Exported Method Node");
                return;
            }

            if (Descriptor.Parameters != null && Descriptor.Parameters.Length > 0)
            {
                Grid.Add(
                    ProgramNodeWidgetBuilder.Instance.Label.Get($"{Descriptor.Name}(")
                );

                _argInputs = new List<WC_InputSource>(Descriptor.Parameters.Length);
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
                        WC_InputSource inputSource = ProgramNodeWidgetBuilder.Instance.Inputfield.Get();
                        Grid.Add(inputSource);
                        _argInputs.Add(inputSource);
                        inputSource.OnValueChanged = (value) =>
                        {
                            
                        };
                    }
                    i++;
                }

                Grid.Add(
                    ProgramNodeWidgetBuilder.Instance.Label.Get(")")
                );
            }
            else
            {
                Grid.Add(
                    ProgramNodeWidgetBuilder.Instance.Label.Get($"{Descriptor.Name}()")
                );
            }

            UpdateContentParent();
        }
    }
}
