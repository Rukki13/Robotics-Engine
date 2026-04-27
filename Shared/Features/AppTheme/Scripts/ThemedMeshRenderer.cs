using TruOS.Shared.Features.AppData;
using UnityEngine;

namespace TruOS.TrubaseUI.Features.AppTheme
{
    /// <summary>
    /// Companion component for MeshRenderer.
    /// Swaps the material based on a material key from the ThemeSchema.
    /// </summary>
    [RequireComponent(typeof(MeshRenderer))]
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public class ThemedMeshRenderer : MonoBehaviour
    {
        [SerializeField] private string materialKey;

        private MeshRenderer _renderer;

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
            _renderer = GetComponent<MeshRenderer>();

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
            if (_renderer == null || string.IsNullOrEmpty(materialKey)) return;
            if (theme != null && theme.TryGetMaterial(materialKey, out var mat))
                _renderer.material = mat;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            _renderer = GetComponent<MeshRenderer>();
            Apply(ThemeResolver.CurrentTheme);
        }
#endif
    }
}
