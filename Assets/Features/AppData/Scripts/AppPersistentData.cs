using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using TruOS.Features.Utilities.Logging;
using UnityEngine;

namespace TruOS.Features.AppData
{
    /// <summary>
    /// Holds static references to app-level persistent data extensions.
    /// Extensions are self-initializing singleton MonoBehaviours that register
    /// themselves here on Awake.
    /// </summary>
    public partial class AppPersistentData : MonoBehaviour
    {
        private static AppPersistentData _instance;
        private static AppPersistentData Instance
        {
            get
            {
                if (!_instance)
                    _instance = FindFirstObjectByType<AppPersistentData>();
                return _instance;
            }
        }
        public static string PATH_ROOT { get; private set; }
        public static string PATH_APPSAVE { get; private set; }

        #region Serialized Fields
        [SerializeField] private MyLogger<AppPersistentData> _logger;
        #endregion

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            PATH_ROOT = Path.Combine(Application.persistentDataPath, "TruOS");
            PATH_APPSAVE = Path.Combine(PATH_ROOT, "app.json");
            Directory.CreateDirectory(PATH_ROOT);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            PATH_ROOT = null;
            PATH_APPSAVE = null;
        }

        #region Unity Lifecycle
        void Awake()
        {
            if (_instance != null && _instance != this)
            {
                _logger.LogError("Multiple instances of AppPersistentData detected! This should never happen. Destroying duplicate.");
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);
        }

        void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
        }
        #endregion
    }

    #region Types
    [Serializable]
    public class SaveData
    {
        #region Static Registry (Editor Only)
#if UNITY_EDITOR
        private static readonly List<SaveData> _allInstances = new();

        /// <summary>All live SaveData instances. Used by the Save Data Browser editor window.</summary>
        public static IReadOnlyList<SaveData> AllInstances => _allInstances;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRegistry()
        {
            _allInstances.Clear();
        }

        internal static void ClearRegistry()
        {
            _allInstances.Clear();
        }
#endif
        #endregion

        [JsonIgnore] public string FilePath { get; private set; }
        [JsonIgnore] public bool IsDirty { get; set; }

        /// <summary>
        /// Base class for all saveable data<br/>
        /// The argument 'path' is relative to the project's path
        /// </summary>
        /// <param name="path">Relative to the project's path</param>
        public SaveData(string path)
        {
            FilePath = path;
#if UNITY_EDITOR
            _allInstances.Add(this);
#endif
        }

        public string SerializeJson()
        {
            return JsonConvert.SerializeObject(this, Formatting.Indented);
        }

        public bool Load()
        {
            try
            {
                MyLogger<SaveData>.StaticLog($"Loading save-data from {FilePath}");
                if (!File.Exists(FilePath)) return false;
                MyLogger<SaveData>.StaticLog($"Found save file at {FilePath}, loading...");
                var json = File.ReadAllText(FilePath);
                MyLogger<SaveData>.StaticLog($"Read JSON: {json}");
                if (!string.IsNullOrWhiteSpace(json))
                    JsonConvert.PopulateObject(json, this);
            }
            catch (Exception ex)
            {
                MyLogger<SaveData>.StaticLogError($"Failed to load save-data at {FilePath}: {ex}");
                return false;
            }
            return true;
        }

        public virtual bool Save()
        {
            try
            {
                var json = SerializeJson();
                File.WriteAllText(FilePath, json);
                IsDirty = false;
            }
            catch (Exception ex)
            {
                MyLogger<SaveData>.StaticLogError($"Failed to write save-data at {FilePath}: {ex}");
                return false;
            }
            return true;
        }
    }
    #endregion
}
