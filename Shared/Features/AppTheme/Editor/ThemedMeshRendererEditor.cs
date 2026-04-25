using System.Collections.Generic;
using TruOS.Shared.Features.AppData;
using TruOS.TrubaseUI.Features.AppTheme;
using UnityEditor;
using UnityEngine;

namespace TruOS.TrubaseUI.Features.AppTheme.Editor
{
    [CustomEditor(typeof(ThemedMeshRenderer))]
    public class ThemedMeshRendererEditor : UnityEditor.Editor
    {
        private SerializedProperty _materialKeyProp;
        private ThemeSchema _schema;
        private List<Theme> _themes;

        // New key creation state
        private bool _creatingNewKey;
        private string _newKeyName = "";
        private Dictionary<Theme, Material> _newKeyMaterials = new();

        private void OnEnable()
        {
            _materialKeyProp = serializedObject.FindProperty("materialKey");
            RefreshThemeData();
        }

        private void RefreshThemeData()
        {
            var settings = AppThemeSettings.Instance;
            _schema = settings != null ? settings.Schema : null;
            _themes = settings != null ? settings.Themes : null;
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            if (_schema == null)
            {
                EditorGUILayout.HelpBox(
                    "ThemeSchema not assigned. Configure it in Project Settings > TruOS > App Theme.",
                    MessageType.Warning);
                DrawDefaultInspector();
                serializedObject.ApplyModifiedProperties();
                return;
            }

            DrawMaterialKeyDropdown();
            DrawMaterialPreview();
            DrawNewKeySection();

            serializedObject.ApplyModifiedProperties();
        }

        private void DrawMaterialKeyDropdown()
        {
            var materialKeys = _schema.MaterialKeys;
            string currentKey = _materialKeyProp.stringValue;

            if (materialKeys.Count == 0)
            {
                EditorGUILayout.HelpBox("No material keys defined in schema.", MessageType.Info);
                EditorGUILayout.PropertyField(_materialKeyProp, new GUIContent("Material Key"));
                return;
            }

            var options = new List<string> { "(None)" };
            options.AddRange(materialKeys);

            int currentIndex = string.IsNullOrEmpty(currentKey) ? 0 : options.IndexOf(currentKey);
            if (currentIndex < 0)
            {
                EditorGUILayout.HelpBox(
                    $"Material key \"{currentKey}\" is not defined in the ThemeSchema.",
                    MessageType.Warning);
                currentIndex = 0;
            }

            int newIndex = EditorGUILayout.Popup("Material Key", currentIndex, options.ToArray());
            _materialKeyProp.stringValue = newIndex == 0 ? "" : options[newIndex];
        }

        private void DrawMaterialPreview()
        {
            string key = _materialKeyProp.stringValue;
            if (string.IsNullOrEmpty(key)) return;

            Theme previewTheme = AppPersistentData.appTheme.ActiveTheme;
            if (previewTheme == null && _themes is { Count: > 0 })
                previewTheme = _themes[0];

            if (previewTheme != null && previewTheme.TryGetMaterial(key, out var mat))
            {
                EditorGUI.BeginDisabledGroup(true);
                EditorGUILayout.ObjectField(
                    new GUIContent("Preview (" + previewTheme.themeName + ")"),
                    mat, typeof(Material), false);
                EditorGUI.EndDisabledGroup();
            }
        }

        private void DrawNewKeySection()
        {
            EditorGUILayout.Space(4);

            if (!_creatingNewKey)
            {
                if (GUILayout.Button("New Key"))
                {
                    _creatingNewKey = true;
                    _newKeyName = "";
                    _newKeyMaterials.Clear();
                    if (_themes != null)
                        foreach (var theme in _themes)
                            _newKeyMaterials[theme] = null;
                }
                return;
            }

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Create New Material Key", EditorStyles.boldLabel);

            _newKeyName = EditorGUILayout.TextField("Key Name", _newKeyName);

            bool nameEmpty = string.IsNullOrWhiteSpace(_newKeyName);
            bool nameExists = !nameEmpty && _schema.HasMaterialKey(_newKeyName);

            if (nameExists)
                EditorGUILayout.HelpBox("This key already exists in the schema.", MessageType.Error);

            if (_themes != null)
            {
                EditorGUILayout.LabelField("Values per Theme", EditorStyles.miniLabel);
                foreach (var theme in _themes)
                {
                    if (!_newKeyMaterials.ContainsKey(theme))
                        _newKeyMaterials[theme] = null;
                    _newKeyMaterials[theme] = (Material)EditorGUILayout.ObjectField(
                        theme.themeName, _newKeyMaterials[theme], typeof(Material), false);
                }
            }

            EditorGUILayout.BeginHorizontal();
            EditorGUI.BeginDisabledGroup(nameEmpty || nameExists);
            if (GUILayout.Button("Create"))
            {
                CreateNewMaterialKey();
                _creatingNewKey = false;
            }
            EditorGUI.EndDisabledGroup();

            if (GUILayout.Button("Cancel"))
                _creatingNewKey = false;
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.EndVertical();
        }

        private void CreateNewMaterialKey()
        {
            Undo.RecordObject(_schema, "Add material key to schema");
            _schema.AddMaterialKey(_newKeyName);
            EditorUtility.SetDirty(_schema);

            if (_themes != null)
            {
                foreach (var theme in _themes)
                {
                    Undo.RecordObject(theme, "Add material entry to theme");
                    var mat = _newKeyMaterials.TryGetValue(theme, out var m) ? m : null;
                    theme.SetMaterial(_newKeyName, mat);
                    EditorUtility.SetDirty(theme);
                }
            }

            _materialKeyProp.stringValue = _newKeyName;
            serializedObject.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
        }
    }
}
