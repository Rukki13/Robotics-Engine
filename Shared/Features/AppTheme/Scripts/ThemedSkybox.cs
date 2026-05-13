using TruOS.Features.AppData;
using UnityEngine;

namespace TruOS.TrubaseUI.Features.AppTheme
{
    /// <summary>
    /// Swaps the skybox material based on a material key from the ThemeSchema.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public class ThemedSkybox : MonoBehaviour
    {
        [SerializeField] private string materialKey;

        public string MaterialKey
        {
            get => materialKey;
            set
            {
                materialKey = value;
                Apply(ThemeResolver.CurrentTheme);
            }
        }

        private void OnEnable()
        {
            if (Application.isPlaying)
            {
                if (AppPersistentData.AppTheme)
                    AppPersistentData.AppTheme.SubscribeOnThemeChanged(OnThemeChanged);
            }
#if UNITY_EDITOR
            else
            {
                AppThemeSettings.EditorThemeChanged += OnThemeChanged;
                Apply(ThemeResolver.CurrentTheme);
            }
#endif
        }

        private void OnDisable()
        {
            if (Application.isPlaying)
            {
                if (AppPersistentData.AppTheme)
                    AppPersistentData.AppTheme.UnsubscribeOnThemeChanged(OnThemeChanged);
            }
#if UNITY_EDITOR
            else
            {
                AppThemeSettings.EditorThemeChanged -= OnThemeChanged;
            }
#endif
        }

        private void OnThemeChanged(Theme theme) => Apply(theme);

        private void Apply(Theme theme)
        {
            if (string.IsNullOrEmpty(materialKey)) return;
            if (theme != null && theme.TryGetMaterial(materialKey, out var mat))
            {
                RenderSettings.skybox = mat;
            }
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            Apply(ThemeResolver.CurrentTheme);
        }
#endif
    }
}
