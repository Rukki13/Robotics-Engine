using System.Collections.Generic;
using System.Reflection;
using TruOS.Features.AppData;
using TruOS.Features.Utilities.Logging;

namespace TruOS.Features.UI.Program
{
    public class WC_ProgramNode_CallMethod : WC_ProgramNode
    {
        /// <summary>
        /// Input sources for the method arguments, ordered according to the method's parameter list.
        /// </summary>
        private List<WC_InputSource> _argInputs;
        private ProgramNode_CallMethod CallMethodNode => Node != null ? Node as ProgramNode_CallMethod : null;
        /// <summary> </summary>
        private ProgramExportedMethod _exportedMethod;

        protected override void Setup()
        {
        }

        public void BindVisualsOnly(ProgramExportedMethod exportedMethod)
        {
            EnsureSetup();
            _exportedMethod = exportedMethod;
            BuildWidget();
        }

        protected override void BuildWidgetInternal()
        {
            if (CallMethodNode == null && _exportedMethod == null)
            {
                MyLogger<WC_ProgramNode_CallMethod>.StaticLogError("Method descriptor is null for Call Exported Method Node");
                return;
            }

            ProgramExportedMethod exportedMethod = CallMethodNode == null ? _exportedMethod : CallMethodNode.ExportedMethod;

            if (exportedMethod.Parameters != null && exportedMethod.Parameters.Length > 0)
            {
                Grid.Add(
                    ProgramNodeWidgetBuilder.Instance.Label.Get($"{exportedMethod.Name}(")
                );

                _argInputs = new List<WC_InputSource>(exportedMethod.Parameters.Length);
                int i = 0;
                foreach (ParameterInfo parameter in exportedMethod.Parameters)
                {
                    int index = i;
                    if (i >= 1 && i < exportedMethod.Parameters.Length)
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
                        if (CallMethodNode != null)
                        {
                            inputSource.SetValue(CallMethodNode.Arguments[index]);
                            var paramType = parameter.ParameterType;
                            inputSource.OnValueChanged = (value) =>
                            {
                                CallMethodNode.Arguments[index] = System.Convert.ChangeType(value, paramType);
                            };
                        }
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
                    ProgramNodeWidgetBuilder.Instance.Label.Get($"{exportedMethod.Name}()")
                );
            }

            UpdateContentParent();
        }
    }
}
