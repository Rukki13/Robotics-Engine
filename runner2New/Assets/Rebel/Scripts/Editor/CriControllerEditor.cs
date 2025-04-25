using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(CriControllerRebel))]
public class CriControllerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        base.OnInspectorGUI();

        if(GUILayout.Button("Test Gripper"))
        {
            ((CriControllerRebel)target).SwitchGripperStatus();
        }

        if (GUILayout.Button("Open Gripper"))
        {
            ((CriControllerRebel)target).TestOpen();
        }

        if (GUILayout.Button("Close Gripper"))
        {
            ((CriControllerRebel)target).TestClose();
        }
    }
}
