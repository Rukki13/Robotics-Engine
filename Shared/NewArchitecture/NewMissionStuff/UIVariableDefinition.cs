using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class UIVariableDefinition : MonoBehaviour
{
    public TMPro.TMP_Text name;
    public TMPro.TMP_Text type;
    public ProgramVariableReference variable;
    
    public void Initialize(ProgramVariableReference variable) {
        this.variable = variable;
        name.text = variable.name;
        type.text = variable.type.Name;
    }

}
