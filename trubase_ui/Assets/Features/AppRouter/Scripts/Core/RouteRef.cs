using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace TruOS.TrubaseUI.Features.AppRouters
{
    /// <summary>
    /// Serializable reference to a Route. Stores the route's full path as a string
    /// and resolves it to the actual Route instance at runtime via reflection.
    ///
    /// Usage:
    ///   [SerializeField] private RouteRef _route;
    ///   void Start() { Route route = _route.Resolve(); }
    ///
    /// In the inspector, a dropdown is automatically shown with all routes
    /// defined in classes marked with [RouteProvider].
    /// </summary>
    [Serializable]
    public struct RouteRef
    {
        [SerializeField] internal string _path;

        /// <summary>The serialized full path of the route (e.g. "/home/dashboard").</summary>
        public string Path => _path;

        /// <summary>
        /// Resolves the stored path to the corresponding Route instance
        /// by scanning all [RouteProvider] classes. Returns null if not found.
        /// </summary>
        public readonly Route Resolve()
        {
            if (string.IsNullOrEmpty(_path)) return null;

            foreach (var (_, route) in GetAllRoutes())
            {
                if (route.FullPath == _path)
                    return route;
            }

            Debug.LogWarning($"[RouteRef] Could not resolve route path: {_path}");
            return null;
        }

        /// <summary>
        /// Enumerates all Route instances from all [RouteProvider]-marked classes.
        /// </summary>
        public static IEnumerable<(string label, Route route)> GetAllRoutes()
        {
            var assemblies = AppDomain.CurrentDomain.GetAssemblies();
            foreach (var assembly in assemblies)
            {
                Type[] types;
                try { types = assembly.GetTypes(); }
                catch (ReflectionTypeLoadException e) { types = e.Types.Where(t => t != null).ToArray(); }

                foreach (var type in types)
                {
                    if (type.GetCustomAttribute<RouteProviderAttribute>() == null)
                        continue;

                    var fields = type.GetFields(BindingFlags.Public | BindingFlags.Static);
                    foreach (var field in fields)
                    {
                        if (typeof(Route).IsAssignableFrom(field.FieldType)
                            && field.GetValue(null) is Route route)
                        {
                            yield return ($"{type.Name}/{field.Name}", route);
                        }
                    }
                }
            }
        }

        public override string ToString() => _path ?? "(none)";
    }
}
