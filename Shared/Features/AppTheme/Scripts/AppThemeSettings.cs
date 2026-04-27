using System.Collections.Generic;
using UnityEngine;

namespace TruOS.TrubaseUI.Features.AppTheme
{
    /// <summary>
    /// Project-wide theme configuration. Referenced via Project Settings > TruOS > App Theme.
    /// Included in builds via PlayerSettings preloaded assets.
    /// </summary>
    public class AppThemeSettings : ScriptableObject
    {
        [SerializeField] private ThemeSchema schema;
        [SerializeField] private List<Theme> themes = new();
        [SerializeField] private Theme editorTheme;

        public ThemeSchema Schema => schema;
        public List<Theme> Themes => themes;
        public Theme EditorTheme => editorTheme;

#if UNITY_EDITOR
        public static event System.Action<Theme> EditorThemeChanged;

        public void SetEditorThemeEditor(Theme theme)
        {
            if (editorTheme == theme) return;
            editorTheme = theme;
            UnityEditor.EditorUtility.SetDirty(this);
            EditorThemeChanged?.Invoke(theme);
        }

        public static void NotifyEditorThemeChangedFromProvider()
        {
            EditorThemeChanged?.Invoke(Instance != null ? Instance.EditorTheme : null);
        }
#endif

        private static AppThemeSettings s_Instance;

        public static AppThemeSettings Instance
        {
            get
            {
                if (s_Instance == null)
                    s_Instance = FindInstance();
                return s_Instance;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            s_Instance = FindInstance();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            s_Instance = null;
        }

        private static AppThemeSettings FindInstance()
        {
            // Preloaded assets are loaded into memory at startup.
            // FindObjectsOfTypeAll searches all loaded assets including preloaded ones.
            var all = Resources.FindObjectsOfTypeAll<AppThemeSettings>();
            return all.Length > 0 ? all[0] : null;
        }

#if UNITY_EDITOR
        // Editor-only: allows the settings provider to assign the instance directly.
        public static void SetInstanceEditor(AppThemeSettings instance)
        {
            s_Instance = instance;
        }
#endif
    }
}
