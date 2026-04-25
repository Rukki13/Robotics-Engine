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
                Apply(AppPersistentData.appTheme.ActiveTheme);
            }
        }

        private void OnEnable()
        {
            _graphic = GetComponent<Graphic>();
            if (_graphic && AppPersistentData.appTheme)
                AppPersistentData.appTheme.SubscribeOnThemeChanged(OnThemeChanged);
        }

        private void OnDisable()
        {
            if (AppPersistentData.appTheme)
                AppPersistentData.appTheme.UnsubscribeOnThemeChanged(OnThemeChanged);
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
            if (AppPersistentData.appTheme)
                Apply(AppPersistentData.appTheme.ActiveTheme);
        }
#endif
    }
}
