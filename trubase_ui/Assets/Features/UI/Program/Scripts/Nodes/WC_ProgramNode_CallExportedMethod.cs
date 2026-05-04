using System.Reflection;
using TruOS.Shared.Features.AppData;
using TruOS.Shared.Utilities.Logging;
using UnityEngine;

namespace TruOS.TrubaseUI.Features.UI.Program
{
    public class WC_ProgramNode_CallExportedMethod : WC_ProgramNode<ProgramNode_CallMethod>
    {
        protected override void BuildWidget()
        {

            Grid.Add(
                ProgramNodeWidgetBuilder.Instance.Label.Get($"{Node.Method.Name}(")
            );

            int i = 0;
            foreach (ParameterInfo parameter in Node.Method.Parameters)
            {
                if (i >= 1 && i < Node.Method.Parameters.Length)
                {
                    Grid.Add(
                        ProgramNodeWidgetBuilder.Instance.Label.Get(STR_COMMA_SPACE)
                    );
                }
                if (parameter.ParameterType == TYPE_FLOAT)
                {
                    Grid.Add(
                        ProgramNodeWidgetBuilder.Instance.Inputfield.Get()
                    );
                }
                else if (parameter.ParameterType == TYPE_INT)
                {
                    Grid.Add(
                        ProgramNodeWidgetBuilder.Instance.Inputfield.Get()
                    );
                }
                else if (parameter.ParameterType == TYPE_STRING)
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