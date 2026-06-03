using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Overlays;
using UnityEngine;

namespace TruOS.TrubaseUI.Features.AppTheme.Editor
{
    [Overlay(typeof(SceneView), OVERLAY_ID, "App Theme", true)]
    [Icon("d_FilterByLabel")]
    public class AppThemeSceneOverlay : IMGUIOverlay
    {
        private const string OVERLAY_ID = "TruOS.AppTheme.SceneOverlay";

        public override void OnGUI()
        {
            var settings = AppThemeSettings.Instance;
            if (settings == null)
            {
                EditorGUILayout.LabelField("App Theme not configured.");
                return;
            }

            var themes = settings.Themes;
            if (themes == null || themes.Count == 0)
            {
                EditorGUILayout.LabelField("No themes configured.");
                return;
            }

            var names = new List<string> { "(none)" };
            var seen = new HashSet<string>();
            for (int i = 0; i < themes.Count; i++)
            {
                var t = themes[i];
                string label = t == null
                    ? "<missing>"
                    : (!string.IsNullOrEmpty(t.themeName) ? t.themeName : t.name);
                // Popup uses display strings as unique keys; disambiguate duplicates.
                string unique = label;
                int suffix = 2;
                while (!seen.Add(unique))
                    unique = $"{label} ({suffix++})";
                names.Add(unique);
            }

            int currentIndex = settings.EditorTheme == null ? 0 : themes.IndexOf(settings.EditorTheme) + 1;
            if (currentIndex < 0) currentIndex = 0;

            int newIndex = EditorGUILayout.Popup("Editor Theme", currentIndex, names.ToArray(), GUILayout.MinWidth(220));
            if (newIndex != currentIndex)
                settings.SetEditorThemeEditor(newIndex == 0 ? null : themes[newIndex - 1]);
        }
    }
}
