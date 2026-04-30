using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TruOS.TrubaseUI.Features.DraggableWidgets.Editor
{
    [CustomEditor(typeof(WC_DragSubject))]
    [CanEditMultipleObjects]
    public class WC_DragSubjectEditor : UnityEditor.Editor
    {
        private SerializedProperty _modeProp;
        private SerializedProperty _tagsProp;
        private SerializedProperty _areaGraphicProp;
        private SerializedProperty _dragSourceProp;

        private void OnEnable()
        {
            _modeProp = serializedObject.FindProperty("mode");
            _tagsProp = serializedObject.FindProperty("tags");
            _areaGraphicProp = serializedObject.FindProperty("areaGraphic");
            _dragSourceProp = serializedObject.FindProperty("dragSource");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUILayout.PropertyField(_modeProp);
            var mode = (DragSubjectMode)_modeProp.enumValueIndex;
            bool isArea = mode == DragSubjectMode.Area || mode == DragSubjectMode.Both;
            bool isDraggable = mode == DragSubjectMode.Draggable || mode == DragSubjectMode.Both;

            EditorGUILayout.Space(4);
            DrawTagsField();

            EditorGUILayout.Space(4);

            if (isArea)
            {
                EditorGUILayout.PropertyField(_areaGraphicProp,
                    new GUIContent("Area Graphic", "Graphic used for hit-testing the drop area."));
                if (_areaGraphicProp.objectReferenceValue == null)
                {
                    EditorGUILayout.HelpBox(
                        "Area mode requires a Graphic for hit-testing. Drop detection will not work.",
                        MessageType.Warning);
                }
            }

            if (isDraggable)
            {
                EditorGUILayout.PropertyField(_dragSourceProp,
                    new GUIContent("Drag Source", "PointerDragEvent that drives drag input."));
                if (_dragSourceProp.objectReferenceValue == null)
                {
                    EditorGUILayout.HelpBox(
                        "Draggable mode requires a PointerDragEvent reference. Drag input will not be received.",
                        MessageType.Warning);
                }
            }

            serializedObject.ApplyModifiedProperties();
        }

        private void DrawTagsField()
        {
            var settings = DraggableWidgetsSettings.Instance;
            if (settings == null)
            {
                settings = DraggableWidgetsSettingsProvider.GetOrCreateSettings();
            }

            var allTags = settings.Tags;
            if (allTags.Count == 0)
            {
                EditorGUILayout.HelpBox(
                    "No tags defined. Open Project Settings > TruOS > Draggable Widgets to add tags.",
                    MessageType.Info);
                return;
            }

            var tagOptions = allTags.ToArray();
            int currentMask = BuildMask(_tagsProp, tagOptions);

            int newMask = EditorGUILayout.MaskField(
                new GUIContent("Tags", "Tags identifying this subject. Defined in Project Settings."),
                currentMask, tagOptions);

            if (newMask != currentMask)
                ApplyMask(_tagsProp, tagOptions, newMask);

            // Surface tags stored on this component but no longer present in settings.
            var unknown = CollectUnknownTags(_tagsProp, allTags);
            if (unknown.Count > 0)
            {
                EditorGUILayout.HelpBox(
                    "These tags are not defined in Project Settings and will be ignored: " +
                    string.Join(", ", unknown),
                    MessageType.Warning);
            }
        }

        private static int BuildMask(SerializedProperty listProp, string[] tagOptions)
        {
            int mask = 0;
            for (int i = 0; i < listProp.arraySize; i++)
            {
                int idx = System.Array.IndexOf(tagOptions, listProp.GetArrayElementAtIndex(i).stringValue);
                if (idx >= 0) mask |= 1 << idx;
            }
            return mask;
        }

        private static void ApplyMask(SerializedProperty listProp, string[] tagOptions, int mask)
        {
            // Preserve any unknown tags that aren't in the options array.
            var preserved = new List<string>();
            for (int i = 0; i < listProp.arraySize; i++)
            {
                var v = listProp.GetArrayElementAtIndex(i).stringValue;
                if (System.Array.IndexOf(tagOptions, v) < 0 && !string.IsNullOrEmpty(v))
                    preserved.Add(v);
            }

            listProp.ClearArray();
            for (int i = 0; i < tagOptions.Length; i++)
            {
                if ((mask & (1 << i)) == 0) continue;
                listProp.arraySize++;
                listProp.GetArrayElementAtIndex(listProp.arraySize - 1).stringValue = tagOptions[i];
            }
            foreach (var v in preserved)
            {
                listProp.arraySize++;
                listProp.GetArrayElementAtIndex(listProp.arraySize - 1).stringValue = v;
            }
        }

        private static List<string> CollectUnknownTags(SerializedProperty listProp, IReadOnlyList<string> allTags)
        {
            var unknown = new List<string>();
            for (int i = 0; i < listProp.arraySize; i++)
            {
                var v = listProp.GetArrayElementAtIndex(i).stringValue;
                if (string.IsNullOrEmpty(v)) continue;
                if (!allTags.Contains(v)) unknown.Add(v);
            }
            return unknown;
        }
    }
}
