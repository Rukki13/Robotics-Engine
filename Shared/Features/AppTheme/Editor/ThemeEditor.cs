using System.Linq;
using TruOS.Features.AppData;
using TruOS.Shared.Features.AppData;
using TruOS.TrubaseUI.Features.AppTheme;
using UnityEditor;
using UnityEngine;

namespace TruOS.TrubaseUI.Features.AppTheme.Editor
{
    [CustomEditor(typeof(Theme))]
    public class ThemeEditor : UnityEditor.Editor
    {
        private Theme _theme;
        private ThemeSchema _schema;

        private bool _colorsFoldout = true;
        private bool _spritesFoldout = true;
        private bool _materialsFoldout = true;

        private void OnEnable()
        {
            _theme = (Theme)target;
            var settings = AppThemeSettings.Instance;
            _schema = settings != null ? settings.Schema : null;
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            // Theme name
            EditorGUILayout.PropertyField(serializedObject.FindProperty("themeName"));
            EditorGUILayout.Space(4);

            // Action buttons
            EditorGUILayout.BeginHorizontal();
            if (_schema != null && GUILayout.Button("Sync with Schema"))
                SyncWithSchema();
            if (Application.isPlaying && GUILayout.Button("Apply to Scene"))
                AppPersistentData.AppTheme.SetTheme(_theme);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(8);

            if (_schema == null)
            {
                EditorGUILayout.HelpBox(
                    "ThemeSchema not assigned. Configure it in Project Settings > TruOS > App Theme.",
                    MessageType.Warning);
                DrawDefaultInspector();
                serializedObject.ApplyModifiedProperties();
                return;
            }

            // Draw entries grouped by type
            DrawColorEntries();
            DrawSpriteEntries();
            DrawMaterialEntries();

            serializedObject.ApplyModifiedProperties();
        }

        private void DrawColorEntries()
        {
            _colorsFoldout = EditorGUILayout.Foldout(_colorsFoldout,
                $"Colors ({_theme.Colors.Count})", true, EditorStyles.foldoutHeader);
            if (!_colorsFoldout) return;

            EditorGUI.indentLevel++;
            bool changed = false;

            for (int i = 0; i < _theme.Colors.Count; i++)
            {
                var entry = _theme.Colors[i];
                var newColor = EditorGUILayout.ColorField(entry.key, entry.color);
                if (newColor != entry.color)
                {
                    Undo.RecordObject(_theme, "Change theme color");
                    _theme.SetColor(entry.key, newColor);
                    changed = true;
                }
            }

            if (changed) EditorUtility.SetDirty(_theme);
            EditorGUI.indentLevel--;
        }

        private void DrawSpriteEntries()
        {
            _spritesFoldout = EditorGUILayout.Foldout(_spritesFoldout,
                $"Sprites ({_theme.Sprites.Count})", true, EditorStyles.foldoutHeader);
            if (!_spritesFoldout) return;

            EditorGUI.indentLevel++;
            bool changed = false;

            for (int i = 0; i < _theme.Sprites.Count; i++)
            {
                var entry = _theme.Sprites[i];
                var newSprite = (Sprite)EditorGUILayout.ObjectField(
                    entry.key, entry.sprite, typeof(Sprite), false);
                if (newSprite != entry.sprite)
                {
                    Undo.RecordObject(_theme, "Change theme sprite");
                    _theme.SetSprite(entry.key, newSprite);
                    changed = true;
                }
            }

            if (changed) EditorUtility.SetDirty(_theme);
            EditorGUI.indentLevel--;
        }

        private void DrawMaterialEntries()
        {
            _materialsFoldout = EditorGUILayout.Foldout(_materialsFoldout,
                $"Materials ({_theme.Materials.Count})", true, EditorStyles.foldoutHeader);
            if (!_materialsFoldout) return;

            EditorGUI.indentLevel++;
            bool changed = false;

            for (int i = 0; i < _theme.Materials.Count; i++)
            {
                var entry = _theme.Materials[i];
                var newMat = (Material)EditorGUILayout.ObjectField(
                    entry.key, entry.material, typeof(Material), false);
                if (newMat != entry.material)
                {
                    Undo.RecordObject(_theme, "Change theme material");
                    _theme.SetMaterial(entry.key, newMat);
                    changed = true;
                }
            }

            if (changed) EditorUtility.SetDirty(_theme);
            EditorGUI.indentLevel--;
        }

        private void SyncWithSchema()
        {
            Undo.RecordObject(_theme, "Sync theme with schema");

            // Add missing color keys
            foreach (var key in _schema.ColorKeys)
            {
                if (!_theme.Colors.Any(c => c.key == key))
                    _theme.SetColor(key, Color.white);
            }

            // Add missing sprite keys
            foreach (var key in _schema.SpriteKeys)
            {
                if (!_theme.Sprites.Any(s => s.key == key))
                    _theme.SetSprite(key, null);
            }

            // Add missing material keys
            foreach (var key in _schema.MaterialKeys)
            {
                if (!_theme.Materials.Any(m => m.key == key))
                    _theme.SetMaterial(key, null);
            }

            // Remove keys not in schema
            foreach (var entry in _theme.Colors.ToList())
            {
                if (!_schema.HasColorKey(entry.key))
                    _theme.RemoveColor(entry.key);
            }

            foreach (var entry in _theme.Sprites.ToList())
            {
                if (!_schema.HasSpriteKey(entry.key))
                    _theme.RemoveSprite(entry.key);
            }

            foreach (var entry in _theme.Materials.ToList())
            {
                if (!_schema.HasMaterialKey(entry.key))
                    _theme.RemoveMaterial(entry.key);
            }

            EditorUtility.SetDirty(_theme);
            AssetDatabase.SaveAssets();
        }
    }
}
