using System.Linq;
using Cysharp.Threading.Tasks;
using TruOS.TrubaseUI.Features.AppTheme;
using UnityEngine;
using UnityEngine.Events;

namespace TruOS.Shared.Features.AppData
{
    public class AppTheme : AppPersistentDataExtension<AppTheme>
    {
        public Theme ActiveTheme { get; private set; }

        private UnityAction<Theme> _onThemeChanged;

        protected override void SetStaticReference() => AppPersistentData.appTheme = this;
        protected override void ClearStaticReference() => AppPersistentData.appTheme = null;

        protected override UniTask OnInitializeAsync()
        {
            SetTheme(AppStaticData.AppTheme.DefaultTheme);
            return UniTask.CompletedTask;
        }

        protected override void OnCleanup()
        {
            ActiveTheme = null;
            _onThemeChanged = null;
        }

        public void SetTheme(Theme theme)
        {
            if (theme == null) return;
            ActiveTheme = theme;
            theme.Initialize();
            _onThemeChanged?.Invoke(theme);
        }

        public void SetTheme(string themeName)
        {
            AssertInitialized();
            var themes = AppStaticData.AppTheme.AvailableThemes;
            if (themes == null) return;
            var theme = themes.FirstOrDefault(t => t.themeName == themeName);
            if (theme != null) SetTheme(theme);
        }

        public void SubscribeOnThemeChanged(UnityAction<Theme> callback)
        {
            _onThemeChanged += callback;
            if (ActiveTheme != null) callback.Invoke(ActiveTheme);
        }

        public void UnsubscribeOnThemeChanged(UnityAction<Theme> callback)
        {
            _onThemeChanged -= callback;
        }

        public Color GetColor(string key)
        {
            AssertInitialized();
            if (ActiveTheme != null && ActiveTheme.TryGetColor(key, out var c)) return c;
            return Color.magenta;
        }

        public Sprite GetSprite(string key)
        {
            AssertInitialized();
            if (ActiveTheme != null && ActiveTheme.TryGetSprite(key, out var s)) return s;
            return null;
        }

        public Material GetMaterial(string key)
        {
            AssertInitialized();
            if (ActiveTheme != null && ActiveTheme.TryGetMaterial(key, out var m)) return m;
            return null;
        }
    }

    // Static reference on AppPersistentData
    public partial class AppPersistentData : MonoBehaviour
    {
        public static AppTheme appTheme;
    }
}
