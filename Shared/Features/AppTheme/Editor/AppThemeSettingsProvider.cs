using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TruOS.TrubaseUI.Features.AppTheme.Editor
{
    public class AppThemeSettingsProvider : SettingsProvider
    {
        private const string SettingsPath = "Project/TruOS/App Theme";
        private const string SettingsAssetPath = "Assets/Features/AppTheme/Data/AppThemeSettings.asset";

        private SerializedObject _serializedSettings;

        private AppThemeSettingsProvider()
            : base(SettingsPath, SettingsScope.Project) { }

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

            EditorGUILayout.LabelField("App Theme", EditorStyles.boldLabel);
            EditorGUILayout.Space(4);

            EditorGUILayout.PropertyField(
                _serializedSettings.FindProperty("schema"),
                new GUIContent("Theme Schema", "The ThemeSchema asset that defines all available keys."));

            EditorGUILayout.Space(4);

            EditorGUILayout.PropertyField(
                _serializedSettings.FindProperty("themes"),
                new GUIContent("Themes", "All Theme assets available to the application."),
                true);

            if (_serializedSettings.ApplyModifiedProperties())
            {
                EnsurePreloadedAsset(GetOrCreateSettings());
            }
        }

        internal static AppThemeSettings GetOrCreateSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<AppThemeSettings>(SettingsAssetPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<AppThemeSettings>();
                AssetDatabase.CreateAsset(settings, SettingsAssetPath);
                AssetDatabase.SaveAssets();
                EnsurePreloadedAsset(settings);
            }

            AppThemeSettings.SetInstanceEditor(settings);
            return settings;
        }

        internal static void EnsurePreloadedAsset(AppThemeSettings settings)
        {
            var preloaded = PlayerSettings.GetPreloadedAssets().ToList();
            // Remove nulls and duplicates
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
            return new AppThemeSettingsProvider
            {
                keywords = new HashSet<string>(new[] { "theme", "app theme", "schema", "truos" })
            };
        }
    }
}
