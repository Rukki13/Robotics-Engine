using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class EnvironmentEditorButton : MonoBehaviour
{
    public Button button;
    public Image icon;

    public CustomRobotEditor editorReference;


    public void Initialize(CustomRobotEditor editorReference) {
        this.editorReference = editorReference;
        icon.sprite = editorReference.icon;

    }


    public void OnClick() {
        EnvironmentView.main.TryShowEditor(editorReference);
    }

}
