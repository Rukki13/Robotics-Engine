using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TruOS.TrubaseUI.Features.DraggableWidgets.Editor
{
    public class DraggableWidgetsSettingsProvider : SettingsProvider
    {
        private const string SETTINGS_PATH = "Project/TruOS/Draggable Widgets";
        private const string SETTINGS_ASSET_NAME = "DraggableWidgetsSettings.asset";
        private const string SETTINGS_ASSET_DIRECTORY = "Assets/Features/UI/DraggableWidgets/Data";
        private static string SettingsAssetPath => Path.Combine(SETTINGS_ASSET_DIRECTORY, SETTINGS_ASSET_NAME);

        private SerializedObject _serializedSettings;
        private string _newTagName = "";
        private Vector2 _scroll;

        private DraggableWidgetsSettingsProvider()
            : base(SETTINGS_PATH, SettingsScope.Project) { }

        public override void OnActivate(string searchContext, UnityEngine.UIElements.VisualElement rootElement)
        {
            var settings = GetOrCreateSettings();
            _serializedSettings = new SerializedObject(settings);
        }

        public override void OnGUI(string searchContext)
        {
            if (_serializedSettings == null || _serializedSettings.targetObject == null)
            {
                var settings = GetOrCreateSettings();
                _serializedSettings = new SerializedObject(settings);
            }

            _serializedSettings.Update();

            _scroll = EditorGUILayout.BeginScrollView(_scroll);

            EditorGUILayout.LabelField("Draggable Widgets", EditorStyles.boldLabel);
            EditorGUILayout.Space(4);

            DrawTagsSection();
            EditorGUILayout.Space(8);
            DrawRulesSection();

            EditorGUILayout.EndScrollView();

            if (_serializedSettings.ApplyModifiedProperties())
            {
                EnsurePreloadedAsset(GetOrCreateSettings());
            }
        }

        private void DrawTagsSection()
        {
            EditorGUILayout.LabelField("Tags", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Tags identify drag subjects. Compatibility rules below decide which draggable tags " +
                "an area tag will accept.", MessageType.None);

            var tagsProp = _serializedSettings.FindProperty("tags");
            for (int i = 0; i < tagsProp.arraySize; i++)
            {
                var tagProp = tagsProp.GetArrayElementAtIndex(i);
                EditorGUILayout.BeginHorizontal();
                tagProp.stringValue = EditorGUILayout.TextField(tagProp.stringValue);
                if (GUILayout.Button("Remove", GUILayout.Width(80)))
                {
                    var settings = (DraggableWidgetsSettings)_serializedSettings.targetObject;
                    Undo.RecordObject(settings, "Remove tag");
                    settings.RemoveTag(tagProp.stringValue);
                    EditorUtility.SetDirty(settings);
                    _serializedSettings.Update();
                    EditorGUILayout.EndHorizontal();
                    return;
                }
                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.Space(2);
            EditorGUILayout.BeginHorizontal();
            _newTagName = EditorGUILayout.TextField("New Tag", _newTagName);
            var settingsObj = (DraggableWidgetsSettings)_serializedSettings.targetObject;
            bool canAdd = !string.IsNullOrWhiteSpace(_newTagName) && !settingsObj.HasTag(_newTagName);
            EditorGUI.BeginDisabledGroup(!canAdd);
            if (GUILayout.Button("Add", GUILayout.Width(80)))
            {
                Undo.RecordObject(settingsObj, "Add tag");
                settingsObj.AddTag(_newTagName);
                EditorUtility.SetDirty(settingsObj);
                _newTagName = "";
                _serializedSettings.Update();
                GUI.FocusControl(null);
            }
            EditorGUI.EndDisabledGroup();
            EditorGUILayout.EndHorizontal();
        }

        private void DrawRulesSection()
        {
            EditorGUILayout.LabelField("Compatibility Rules", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Each rule says: \"Areas with this tag accept draggables with any of these tags.\"",
                MessageType.None);

            var settings = (DraggableWidgetsSettings)_serializedSettings.targetObject;
            var rulesProp = _serializedSettings.FindProperty("rules");
            var allTags = settings.Tags;

            if (allTags.Count == 0)
            {
                EditorGUILayout.HelpBox("Add tags above before defining rules.", MessageType.Info);
                return;
            }

            var tagOptions = allTags.ToArray();

            for (int i = 0; i < rulesProp.arraySize; i++)
            {
                var ruleProp = rulesProp.GetArrayElementAtIndex(i);
                var areaTagProp = ruleProp.FindPropertyRelative("areaTag");
                var acceptedProp = ruleProp.FindPropertyRelative("acceptedDraggableTags");

                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.BeginHorizontal();

                int currentAreaIndex = System.Array.IndexOf(tagOptions, areaTagProp.stringValue);
                int newAreaIndex = EditorGUILayout.Popup(
                    "Area Tag", Mathf.Max(currentAreaIndex, 0), tagOptions);
                if (newAreaIndex != currentAreaIndex && newAreaIndex >= 0)
                    areaTagProp.stringValue = tagOptions[newAreaIndex];

                if (GUILayout.Button("Remove", GUILayout.Width(80)))
                {
                    rulesProp.DeleteArrayElementAtIndex(i);
                    EditorGUILayout.EndHorizontal();
                    EditorGUILayout.EndVertical();
                    return;
                }
                EditorGUILayout.EndHorizontal();

                int currentMask = BuildMask(acceptedProp, tagOptions);
                int newMask = EditorGUILayout.MaskField("Accepts", currentMask, tagOptions);
                if (newMask != currentMask)
                    ApplyMask(acceptedProp, tagOptions, newMask);

                EditorGUILayout.EndVertical();
                EditorGUILayout.Space(2);
            }

            if (GUILayout.Button("Add Rule"))
            {
                rulesProp.arraySize++;
                var newRule = rulesProp.GetArrayElementAtIndex(rulesProp.arraySize - 1);
                newRule.FindPropertyRelative("areaTag").stringValue = tagOptions[0];
                newRule.FindPropertyRelative("acceptedDraggableTags").ClearArray();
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
            listProp.ClearArray();
            for (int i = 0; i < tagOptions.Length; i++)
            {
                if ((mask & (1 << i)) == 0) continue;
                listProp.arraySize++;
                listProp.GetArrayElementAtIndex(listProp.arraySize - 1).stringValue = tagOptions[i];
            }
        }

        internal static DraggableWidgetsSettings GetOrCreateSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<DraggableWidgetsSettings>(SettingsAssetPath);
            if (settings == null)
            {
                if (!Directory.Exists(SETTINGS_ASSET_DIRECTORY))
                {
                    Directory.CreateDirectory(SETTINGS_ASSET_DIRECTORY);
                }
                settings = ScriptableObject.CreateInstance<DraggableWidgetsSettings>();
                AssetDatabase.CreateAsset(settings, SettingsAssetPath);
                AssetDatabase.SaveAssets();
                EnsurePreloadedAsset(settings);
            }

            DraggableWidgetsSettings.SetInstanceEditor(settings);
            return settings;
        }

        internal static void EnsurePreloadedAsset(DraggableWidgetsSettings settings)
        {
            var preloaded = PlayerSettings.GetPreloadedAssets().ToList();
            preloaded.RemoveAll(a => a == null);
            if (!preloaded.Contains(settings))
            {
                preloaded.Add(settings);
                PlayerSettings.SetPreloadedAssets(preloaded.ToArray());
            }
        }

        [SettingsProvider]
        public static SettingsProvider CreateProvider()
        {
            return new DraggableWidgetsSettingsProvider
            {
                keywords = new HashSet<string>(new[]
                {
                    "draggable", "drag", "drop", "widgets", "tags", "compatibility", "truos"
                })
            };
        }
    }
}
