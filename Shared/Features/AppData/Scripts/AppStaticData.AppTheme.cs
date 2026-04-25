using System.Collections.Generic;
using TruOS.TrubaseUI.Features.AppTheme;
using UnityEngine;

namespace TruOS.Shared.Features.AppData
{
    public partial class AppStaticData
    {
        public static class AppTheme
        {
            public static ThemeSchema Schema { get; private set; }
            public static List<Theme> AvailableThemes { get; private set; }
            public static Theme DefaultTheme => AvailableThemes is { Count: > 0 } ? AvailableThemes[0] : null;

            [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
            internal static void Initialize()
            {
                var settings = AppThemeSettings.Instance;
                if (settings == null)
                {
                    Debug.LogWarning(
                        "[AppStaticData.AppTheme] AppThemeSettings not found. " +
                        "Configure it in Project Settings > TruOS > App Theme.");
                    return;
                }

                Schema = settings.Schema;
                AvailableThemes = settings.Themes;

                if (Schema == null)
                    Debug.LogWarning(
                        "[AppStaticData.AppTheme] ThemeSchema not assigned. " +
                        "Set it in Project Settings > TruOS > App Theme.");

                if (AvailableThemes == null || AvailableThemes.Count == 0)
                    Debug.LogWarning(
                        "[AppStaticData.AppTheme] No themes assigned. " +
                        "Add themes in Project Settings > TruOS > App Theme.");
            }

            [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
            private static void Reset()
            {
                Schema = null;
                AvailableThemes = null;
            }
        }
    }
}
