using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TruOS.TrubaseUI.Features.AppRouters.Editor
{
    [CustomPropertyDrawer(typeof(RouteRef))]
    public class RouteRefDrawer : PropertyDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            var pathProp = property.FindPropertyRelative("_path");
            string currentPath = pathProp.stringValue;
            string display = string.IsNullOrEmpty(currentPath) ? "(None)" : currentPath;

            EditorGUI.BeginProperty(position, label, property);

            Rect labelRect = new(position.x, position.y, EditorGUIUtility.labelWidth, position.height);
            Rect buttonRect = new(position.x + EditorGUIUtility.labelWidth, position.y,
                position.width - EditorGUIUtility.labelWidth, position.height);

            EditorGUI.LabelField(labelRect, label);

            if (EditorGUI.DropdownButton(buttonRect, new GUIContent(display), FocusType.Keyboard))
            {
                var menu = new GenericMenu();

                menu.AddItem(new GUIContent("(None)"), string.IsNullOrEmpty(currentPath), () =>
                {
                    pathProp.stringValue = "";
                    pathProp.serializedObject.ApplyModifiedProperties();
                });

                // Group routes by their [RouteProvider] class, then build hierarchical menus
                // using the route's parent chain for nesting.
                var routesByProvider = new Dictionary<string, List<(string fieldName, Route route)>>();
                foreach (var (routeLabel, route) in RouteRef.GetAllRoutes())
                {
                    // routeLabel is "ClassName/FieldName"
                    int slashIndex = routeLabel.IndexOf('/');
                    string providerName = routeLabel[..slashIndex];
                    string fieldName = routeLabel[(slashIndex + 1)..];

                    if (!routesByProvider.TryGetValue(providerName, out var list))
                    {
                        list = new List<(string, Route)>();
                        routesByProvider[providerName] = list;
                    }
                    list.Add((fieldName, route));
                }

                foreach (var (providerName, routes) in routesByProvider)
                {
                    // Collect all route paths so we can check if a route has children.
                    var allPaths = new HashSet<string>(routes.Select(r => r.route.FullPath));

                    // Sort: roots first, then by depth, so parents appear before children.
                    var sorted = routes.OrderBy(r => r.route.GetChain().Count).ToList();

                    foreach (var (fieldName, route) in sorted)
                    {
                        var chain = route.GetChain();
                        bool hasChildren = routes.Any(r => r.route.Parent == route);

                        string menuPath;
                        if (hasChildren)
                        {
                            // Parent with children: show as "parent/./" so it sits
                            // alongside its children in the submenu.
                            menuPath = providerName + "/" +
                                string.Join("/", chain.Select(r => r.Segment)) + "/.";
                        }
                        else
                        {
                            menuPath = providerName + "/" +
                                string.Join("/", chain.Select(r => r.Segment));
                        }

                        string path = route.FullPath;
                        menu.AddItem(
                            new GUIContent(menuPath),
                            currentPath == path,
                            () =>
                            {
                                pathProp.stringValue = path;
                                pathProp.serializedObject.ApplyModifiedProperties();
                            });
                    }
                }

                menu.DropDown(buttonRect);
            }

            EditorGUI.EndProperty();
        }
    }
}
