using System.Collections.Generic;
using TruOS.Shared.Features.AppData;
using TruOS.TrubaseUI.Features.AppTheme;
using UnityEditor;
using UnityEngine;

namespace TruOS.TrubaseUI.Features.AppTheme.Editor
{
    [CustomEditor(typeof(ThemedGraphic))]
    public class ThemedGraphicEditor : UnityEditor.Editor
    {
        private SerializedProperty _colorKeyProp;
        private ThemeSchema _schema;
        private List<Theme> _themes;

        // New key creation state
        private bool _creatingNewKey;
        private string _newKeyName = "";
        private Dictionary<Theme, Color> _newKeyColors = new();

        private void OnEnable()
        {
            _colorKeyProp = serializedObject.FindProperty("colorKey");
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

            DrawColorKeyDropdown();
            DrawColorPreview();
            DrawNewKeySection();

            serializedObject.ApplyModifiedProperties();
        }

        private void DrawColorKeyDropdown()
        {
            var colorKeys = _schema.ColorKeys;
            string currentKey = _colorKeyProp.stringValue;

            if (colorKeys.Count == 0)
            {
                EditorGUILayout.HelpBox("No color keys defined in schema.", MessageType.Info);
                EditorGUILayout.PropertyField(_colorKeyProp, new GUIContent("Color Key"));
                return;
            }

            // Build display options: ["(None)", "primaryColor", "secondaryColor", ...]
            var options = new List<string> { "(None)" };
            options.AddRange(colorKeys);

            int currentIndex = string.IsNullOrEmpty(currentKey) ? 0 : options.IndexOf(currentKey);
            if (currentIndex < 0)
            {
                // Key exists on component but not in schema
                EditorGUILayout.HelpBox(
                    $"Color key \"{currentKey}\" is not defined in the ThemeSchema.",
                    MessageType.Warning);
                currentIndex = 0;
            }

            int newIndex = EditorGUILayout.Popup("Color Key", currentIndex, options.ToArray());
            _colorKeyProp.stringValue = newIndex == 0 ? "" : options[newIndex];
        }

        private void DrawColorPreview()
        {
            string key = _colorKeyProp.stringValue;
            if (string.IsNullOrEmpty(key)) return;

            // Try to resolve from active theme, or the first available theme
            Theme previewTheme = AppPersistentData.appTheme.ActiveTheme;
            if (previewTheme == null && _themes is { Count: > 0 })
                previewTheme = _themes[0];

            if (previewTheme != null && previewTheme.TryGetColor(key, out var color))
            {
                EditorGUI.BeginDisabledGroup(true);
                EditorGUILayout.ColorField(
                    new GUIContent("Preview (" + previewTheme.themeName + ")"), color);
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
                    _newKeyColors.Clear();
                    if (_themes != null)
                        foreach (var theme in _themes)
                            _newKeyColors[theme] = Color.white;
                }
                return;
            }

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Create New Color Key", EditorStyles.boldLabel);

            _newKeyName = EditorGUILayout.TextField("Key Name", _newKeyName);

            // Validate
            bool nameEmpty = string.IsNullOrWhiteSpace(_newKeyName);
            bool nameExists = !nameEmpty && _schema.HasColorKey(_newKeyName);

            if (nameExists)
                EditorGUILayout.HelpBox("This key already exists in the schema.", MessageType.Error);

            // Color picker per theme
            if (_themes != null)
            {
                EditorGUILayout.LabelField("Values per Theme", EditorStyles.miniLabel);
                foreach (var theme in _themes)
                {
                    if (!_newKeyColors.ContainsKey(theme))
                        _newKeyColors[theme] = Color.white;
                    _newKeyColors[theme] = EditorGUILayout.ColorField(
                        theme.themeName, _newKeyColors[theme]);
                }
            }

            EditorGUILayout.BeginHorizontal();
            EditorGUI.BeginDisabledGroup(nameEmpty || nameExists);
            if (GUILayout.Button("Create"))
            {
                CreateNewColorKey();
                _creatingNewKey = false;
            }
            EditorGUI.EndDisabledGroup();

            if (GUILayout.Button("Cancel"))
                _creatingNewKey = false;
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.EndVertical();
        }

        private void CreateNewColorKey()
        {
            Undo.RecordObject(_schema, "Add color key to schema");
            _schema.AddColorKey(_newKeyName);
            EditorUtility.SetDirty(_schema);

            if (_themes != null)
            {
                foreach (var theme in _themes)
                {
                    Undo.RecordObject(theme, "Add color entry to theme");
                    var color = _newKeyColors.TryGetValue(theme, out var c) ? c : Color.white;
                    theme.SetColor(_newKeyName, color);
                    EditorUtility.SetDirty(theme);
                }
            }

            _colorKeyProp.stringValue = _newKeyName;
            serializedObject.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
        }
    }
}
