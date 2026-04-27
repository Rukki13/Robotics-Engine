using TruOS.Shared.Features.AppData;
using UnityEngine;

namespace TruOS.TrubaseUI.Features.AppTheme
{
    public static class ThemeResolver
    {
        public static Theme CurrentTheme
        {
            get
            {
                if (Application.isPlaying)
                    return AppPersistentData.AppTheme != null
                        ? AppPersistentData.AppTheme.ActiveTheme
                        : null;

                var settings = AppThemeSettings.Instance;
                return settings != null ? settings.EditorTheme : null;
            }
        }
    }
}
