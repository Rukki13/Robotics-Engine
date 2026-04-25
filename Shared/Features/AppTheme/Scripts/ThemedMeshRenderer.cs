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
                Apply(AppPersistentData.appTheme.ActiveTheme);
            }
        }

        private void OnEnable()
        {
            _renderer = GetComponent<MeshRenderer>();
            AppPersistentData.appTheme.SubscribeOnThemeChanged(OnThemeChanged);
        }

        private void OnDisable()
        {
            AppPersistentData.appTheme.UnsubscribeOnThemeChanged(OnThemeChanged);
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
            Apply(AppPersistentData.appTheme.ActiveTheme);
        }
#endif
    }
}
