using TruOS.Shared.Features.AppData;
using UnityEngine;
using UnityEngine.UI;

namespace TruOS.TrubaseUI.Features.AppTheme
{
    /// <summary>
    /// Companion component for any Graphic (Image, RawImage, TMP_Text, etc.).
    /// Applies a theme color to the target Graphic based on a color key from the ThemeSchema.
    /// </summary>
    [RequireComponent(typeof(Graphic))]
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public class ThemedGraphic : MonoBehaviour
    {
        [SerializeField] private string colorKey;

        private Graphic _graphic;

        public string ColorKey
        {
            get => colorKey;
            set
            {
                colorKey = value;
                Apply(ThemeResolver.CurrentTheme);
            }
        }

        private void OnEnable()
        {
            _graphic = GetComponent<Graphic>();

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
            if (_graphic == null || string.IsNullOrEmpty(colorKey)) return;
            if (theme != null && theme.TryGetColor(colorKey, out var c))
                _graphic.color = c;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            _graphic = GetComponent<Graphic>();
            Apply(ThemeResolver.CurrentTheme);
        }
#endif
    }
}
