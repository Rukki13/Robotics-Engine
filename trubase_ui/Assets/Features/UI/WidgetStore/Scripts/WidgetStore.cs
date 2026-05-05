using System;
using System.Collections.Generic;
using TruOS.Shared.Utilities.Logging;
using UnityEngine;

namespace TruOS.TrubaseUI.Features.UI.WidgetStores
{
    /// <summary>
    /// Serves widget controller instances from prefabs.
    /// Manages lifecycle: instantiates on request, destroys on return.
    /// Prefabs can be assigned in the inspector or registered at runtime.
    /// </summary>
    public class WidgetStore : MonoBehaviour
    {
        private static WidgetStore _instance;
        public static WidgetStore Instance
        {
            get
            {
                if (!_instance)
                    _instance = FindFirstObjectByType<WidgetStore>();
                return _instance;
            }
        }

        #region Serialized Fields
        [Header("Instantiation Target")]
        [SerializeField] private RectTransform _widgetParent;
        [SerializeField] private MyLogger<WidgetStore> _logger;
        #endregion

        #region Private Fields
        private readonly Dictionary<Type, MonoBehaviour> _prefabs = new();
        private readonly Dictionary<Type, MonoBehaviour> _cache = new();
        #endregion

        #region Unity Lifecycle
        void Awake()
        {
            _instance = this;
        }
        #endregion

        #region Public Methods

        /// <summary>
        /// Register a prefab for a widget type. Replaces any existing prefab for that type.
        /// </summary>
        public void Register<T>(T prefab) where T : MonoBehaviour
        {
            if (prefab == null)
            {
                _logger.LogError($"[WidgetStore] Cannot register null prefab for {typeof(T).Name}");
                return;
            }

            _prefabs[typeof(T)] = prefab;
        }

        /// <summary>
        /// Unregister a widget type. Destroys any cached instance.
        /// </summary>
        public void Unregister<T>() where T : MonoBehaviour
        {
            Type type = typeof(T);

            if (_cache.TryGetValue(type, out MonoBehaviour cached) && cached != null)
                Destroy(cached.gameObject);

            _cache.Remove(type);
            _prefabs.Remove(type);
        }

        /// <summary>
        /// Get a widget instance. Returns a cached instance if available, otherwise instantiates from prefab.
        /// </summary>
        public T GetWidget<T>() where T : MonoBehaviour
        {
            Type type = typeof(T);

            if (_cache.TryGetValue(type, out MonoBehaviour cached) && cached != null)
                return (T)cached;

            if (!_prefabs.TryGetValue(type, out MonoBehaviour prefab) || prefab == null)
            {
                _logger.LogError($"[WidgetStore] No prefab registered for {type.Name}");
                return null;
            }

            T instance = Instantiate(prefab, _widgetParent) as T;
            _cache[type] = instance;
            return instance;
        }

        /// <summary>
        /// Return a widget, destroying its GameObject and clearing the cache entry.
        /// </summary>
        public void ReturnWidget<T>(T widget) where T : MonoBehaviour
        {
            if (widget == null) return;

            Type type = typeof(T);
            _cache.Remove(type);
            Destroy(widget.gameObject);
        }

        /// <summary>
        /// Check if a prefab is registered for a widget type.
        /// </summary>
        public bool HasWidget<T>() where T : MonoBehaviour
        {
            return _prefabs.ContainsKey(typeof(T));
        }

        #endregion
    }
}