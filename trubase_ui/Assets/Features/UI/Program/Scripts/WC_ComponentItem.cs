using System.Linq;
using TMPro;
using TruOS.Shared.Features.AppData;
using UnityEngine;

namespace TruOS.TrubaseUI.Features.UI.Program
{
    public class WC_ComponentItem : MonoBehaviour
    {
        [SerializeField] private TMP_Text _titleText;

        public void Initialize(ProgramExportedMethod method)
        {
            string parameters = string.Join(", ", method.MethodInfo.GetParameters().Select(p => $"{p.Name}"));
            if (method.ReturnType == typeof(void))
                _titleText.text = $"{method.Name}({parameters})";
            else
                _titleText.text = $"{method.Name}({parameters}): {method.ReturnType.Name}";
        }

        public void Initialize(ProgramExportedField field)
        {
            _titleText.text = $"{field.Name}: {field.Type.Name}";
        }
    }
}