using System.Collections.Generic;
using TruOS.TrubaseUI.Features.AppTheme;
using UnityEditor;
using UnityEngine;

namespace TruOS.TrubaseUI.Features.AppTheme.Editor
{
    [CustomEditor(typeof(ThemeSchema))]
    public class ThemeSchemaEditor : UnityEditor.Editor
    {
        private ThemeSchema _schema;
        private List<Theme> _themes;

        private bool _colorsFoldout = true;
        private bool _spritesFoldout = true;
        private bool _materialsFoldout = true;

        private string _newColorKey = "";
        private string _newSpriteKey = "";
        private string _newMaterialKey = "";

        private void OnEnable()
        {
            _schema = (ThemeSchema)target;
            var settings = AppThemeSettings.Instance;
            _themes = settings != null ? settings.Themes : new List<Theme>();
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            DrawAutoPopulateButton();
            EditorGUILayout.Space(8);

            DrawKeyGroup("Colors", _schema.ColorKeys, ref _colorsFoldout,
                ref _newColorKey, AddColorKey, RemoveColorKey);
            DrawKeyGroup("Sprites", _schema.SpriteKeys, ref _spritesFoldout,
                ref _newSpriteKey, AddSpriteKey, RemoveSpriteKey);
            DrawKeyGroup("Materials", _schema.MaterialKeys, ref _materialsFoldout,
                ref _newMaterialKey, AddMaterialKey, RemoveMaterialKey);

            serializedObject.ApplyModifiedProperties();
        }

        private void DrawAutoPopulateButton()
        {
            if (!GUILayout.Button("Auto-populate Common Keys")) return;

            Undo.RecordObject(_schema, "Auto-populate theme schema");

            string[] commonColors =
            {
                "Primary", "PrimaryVariant", "Secondary", "SecondaryVariant",
                "Background", "Surface", "Error",
                "OnPrimary", "OnSecondary", "OnBackground", "OnSurface", "OnError"
            };

            foreach (var key in commonColors)
                _schema.AddColorKey(key);

            EditorUtility.SetDirty(_schema);
        }

        private delegate bool AddKeyDelegate(string key);
        private delegate bool RemoveKeyDelegate(string key);

        private void DrawKeyGroup(string label, IReadOnlyList<string> keys,
            ref bool foldout, ref string newKey,
            AddKeyDelegate addKey, RemoveKeyDelegate removeKey)
        {
            foldout = EditorGUILayout.Foldout(foldout, $"{label} ({keys.Count})", true, EditorStyles.foldoutHeader);
            if (!foldout) return;

            EditorGUI.indentLevel++;

            // Existing keys
            string keyToRemove = null;
            foreach (var key in keys)
            {
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField(key);
                if (GUILayout.Button("x", GUILayout.Width(22)))
                    keyToRemove = key;
                EditorGUILayout.EndHorizontal();
            }

            if (keyToRemove != null)
            {
                Undo.RecordObject(_schema, $"Remove {label.ToLower()} key");
                removeKey(keyToRemove);

                // Also remove from all themes
                foreach (var theme in _themes)
                {
                    Undo.RecordObject(theme, "Remove key from theme");
                    if (label == "Colors") theme.RemoveColor(keyToRemove);
                    else if (label == "Sprites") theme.RemoveSprite(keyToRemove);
                    else if (label == "Materials") theme.RemoveMaterial(keyToRemove);
                    EditorUtility.SetDirty(theme);
                }

                EditorUtility.SetDirty(_schema);
            }

            // Add new key
            EditorGUILayout.BeginHorizontal();
            newKey = EditorGUILayout.TextField(newKey);
            EditorGUI.BeginDisabledGroup(string.IsNullOrWhiteSpace(newKey));
            if (GUILayout.Button("+", GUILayout.Width(22)))
            {
                Undo.RecordObject(_schema, $"Add {label.ToLower()} key");
                if (addKey(newKey))
                {
                    // Add default entries to all themes
                    foreach (var theme in _themes)
                    {
                        Undo.RecordObject(theme, "Add default entry to theme");
                        if (label == "Colors") theme.SetColor(newKey, Color.white);
                        else if (label == "Sprites") theme.SetSprite(newKey, null);
                        else if (label == "Materials") theme.SetMaterial(newKey, null);
                        EditorUtility.SetDirty(theme);
                    }

                    EditorUtility.SetDirty(_schema);
                    newKey = "";
                }
            }
            EditorGUI.EndDisabledGroup();
            EditorGUILayout.EndHorizontal();

            EditorGUI.indentLevel--;
        }

        private bool AddColorKey(string key) => _schema.AddColorKey(key);
        private bool RemoveColorKey(string key) => _schema.RemoveColorKey(key);
        private bool AddSpriteKey(string key) => _schema.AddSpriteKey(key);
        private bool RemoveSpriteKey(string key) => _schema.RemoveSpriteKey(key);
        private bool AddMaterialKey(string key) => _schema.AddMaterialKey(key);
        private bool RemoveMaterialKey(string key) => _schema.RemoveMaterialKey(key);
    }
}
