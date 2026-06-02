using UnityEditor;
using UnityEngine;

namespace TruOS.Features.TransformationSpaces.Editor
{
    [CustomEditor(typeof(TransformationSpaceChild))]
    public class TransformationSpaceChildEditor : UnityEditor.Editor
    {
        private SerializedProperty _parentSpaceProp;

        private void OnEnable()
        {
            // Cache the serialized property for _parentSpace
            _parentSpaceProp = serializedObject.FindProperty("_parentSpace");
        }

        public override void OnInspectorGUI()
        {
            // Draw the default inspector for the serialized fields (_parentSpace)
            serializedObject.Update();
            EditorGUILayout.PropertyField(_parentSpaceProp);
            serializedObject.ApplyModifiedProperties();

            // Get the target component
            TransformationSpaceChild child = (TransformationSpaceChild)target;

            // Display the read-only LocalPosition
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Local Position (in parent space)", EditorStyles.boldLabel);
            GUI.enabled = false; // Make the field read-only
            EditorGUILayout.Vector3Field("Value", child.LocalPosition);
            GUI.enabled = true;

            // Optional: Force repaint if needed, but inspector repaints automatically
        }
    }
}