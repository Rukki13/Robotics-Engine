using TruOS.Features.Utilities.Logging;
using UnityEngine;

namespace TruOS.Features.AppData
{
    /// <summary>
    /// ScriptableObject singleton that holds immutable application configuration.
    /// Feature-specific config is added via partial class files.
    /// Place an instance in a Resources folder named "AppStaticData".
    /// </summary>
    [CreateAssetMenu(fileName = "AppStaticData", menuName = "Project/App Data/App Static Data", order = 0)]
    public partial class AppStaticData : ScriptableObject
    {
        private static AppStaticData _instance;
        public static AppStaticData Instance
        {
            get
            {
                if (_instance == null)
                    Initialize();
                return _instance;
            }
        }

        [SerializeField] private Brand _brand;
        public Brand brand => _brand;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            _instance = Resources.Load<AppStaticData>("AppStaticData");

            if (_instance == null)
                MyLogger<AppStaticData>.StaticLogWarning(
                    "AppStaticData asset not found in Resources. " +
                    "Create one via Assets > Create > TruOS > AppStaticData.");
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            _instance = null;
        }
    }
}
