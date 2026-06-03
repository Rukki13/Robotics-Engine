using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using TruOS.Features.Features.AppData;
using TruOS.Features.AppData;

namespace TruOS.Features.Features.AppData.Editor
{
    public class SaveDataBrowserWindow : EditorWindow
    {
        private string _searchQuery = "";
        private Vector2 _scrollPosition;
        private Dictionary<SaveData, bool> _foldoutStates = new();
        private Dictionary<string, bool> _listFoldouts = new();

        [MenuItem("TruOS/Save Data Browser")]
        public static void Open()
        {
            var window = GetWindow<SaveDataBrowserWindow>("Save Data Browser");
            window.minSize = new Vector2(400, 300);
        }

        private void OnDisable()
        {
            _foldoutStates.Clear();
            _listFoldouts.Clear();
        }

        private void OnGUI()
        {
            if (!Application.isPlaying)
            {
                EditorGUILayout.HelpBox(
                    "Save Data Browser is only available in Play Mode. SaveData instances are created at runtime.",
                    UnityEditor.MessageType.Info);
                return;
            }

            DrawToolbar();
            DrawInstances();
        }

        private void OnInspectorUpdate()
        {
            if (Application.isPlaying)
                Repaint();
        }

        private void DrawToolbar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

            EditorGUILayout.LabelField("Search:", GUILayout.Width(50));
            _searchQuery = EditorGUILayout.TextField(_searchQuery, EditorStyles.toolbarSearchField);

            if (GUILayout.Button("Clear", EditorStyles.toolbarButton, GUILayout.Width(45)))
                _searchQuery = "";

            EditorGUILayout.LabelField($"{GetFilteredCount()} instance(s)", EditorStyles.miniLabel, GUILayout.Width(80));

            EditorGUILayout.EndHorizontal();
        }

        private void DrawInstances()
        {
            _scrollPosition = EditorGUILayout.BeginScrollView(_scrollPosition);

            var instances = SaveData.AllInstances;
            if (instances == null || instances.Count == 0)
            {
                EditorGUILayout.LabelField("No SaveData instances registered.", EditorStyles.centeredGreyMiniLabel);
                EditorGUILayout.EndScrollView();
                return;
            }

            for (int i = 0; i < instances.Count; i++)
            {
                var instance = instances[i];
                if (instance == null) continue;

                if (!MatchesSearch(instance)) continue;

                DrawInstance(instance);
            }

            EditorGUILayout.EndScrollView();
        }

        private void DrawInstance(SaveData instance)
        {
            if (!_foldoutStates.ContainsKey(instance))
                _foldoutStates[instance] = false;

            var typeName = instance.GetType().Name;

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            // Header with foldout
            EditorGUILayout.BeginHorizontal();
            _foldoutStates[instance] = EditorGUILayout.Foldout(_foldoutStates[instance], typeName, true, EditorStyles.foldoutHeader);
            EditorGUILayout.EndHorizontal();

            if (_foldoutStates[instance])
            {
                EditorGUI.indentLevel++;

                // FilePath
                DrawReadOnlyField("FilePath", instance.FilePath);

                // Draw all members
                DrawObjectMembers(instance);

                EditorGUI.indentLevel--;
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawObjectMembers(object obj)
        {
            var type = obj.GetType();

            // Public fields
            var fields = type.GetFields(BindingFlags.Public | BindingFlags.Instance);
            foreach (var field in fields)
            {
                var value = field.GetValue(obj);
                var isSearchable = field.GetCustomAttribute<SearchableAttribute>() != null;
                var label = isSearchable ? $"[S] {field.Name}" : field.Name;
                DrawValue(label, value, field.FieldType);
            }

            // Public properties (excluding FilePath — already shown for SaveData)
            var props = type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
            foreach (var prop in props)
            {
                if (prop.Name == "FilePath") continue;
                if (!prop.CanRead) continue;

                try
                {
                    var value = prop.GetValue(obj);
                    var isSearchable = prop.GetCustomAttribute<SearchableAttribute>() != null;
                    var label = isSearchable ? $"[S] {prop.Name}" : prop.Name;
                    DrawValue(label, value, prop.PropertyType);
                }
                catch { }
            }
        }

        private void DrawValue(string label, object value, Type valueType)
        {
            if (value == null)
            {
                DrawReadOnlyField(label, "(null)");
                return;
            }

            // Check if it's a list/collection (but not a string)
            if (value is IList list && valueType != typeof(string))
            {
                var foldoutKey = $"{label}_{value.GetHashCode()}";
                if (!_listFoldouts.ContainsKey(foldoutKey))
                    _listFoldouts[foldoutKey] = false;

                _listFoldouts[foldoutKey] = EditorGUILayout.Foldout(
                    _listFoldouts[foldoutKey], $"{label} ({list.Count} items)", true);

                if (_listFoldouts[foldoutKey])
                {
                    EditorGUI.indentLevel++;
                    for (int i = 0; i < list.Count; i++)
                    {
                        var item = list[i];
                        if (item == null)
                        {
                            DrawReadOnlyField($"[{i}]", "(null)");
                            continue;
                        }

                        // If the item is a simple type, draw inline
                        if (IsSimpleType(item.GetType()))
                        {
                            DrawReadOnlyField($"[{i}]", item.ToString());
                        }
                        else
                        {
                            // Complex object — draw as nested foldout
                            var itemKey = $"{foldoutKey}_{i}";
                            if (!_listFoldouts.ContainsKey(itemKey))
                                _listFoldouts[itemKey] = false;

                            _listFoldouts[itemKey] = EditorGUILayout.Foldout(
                                _listFoldouts[itemKey], $"[{i}] {item.GetType().Name}", true);

                            if (_listFoldouts[itemKey])
                            {
                                EditorGUI.indentLevel++;
                                DrawObjectMembers(item);
                                EditorGUI.indentLevel--;
                            }
                        }
                    }
                    EditorGUI.indentLevel--;
                }
            }
            else
            {
                DrawReadOnlyField(label, value.ToString());
            }
        }

        private bool IsSimpleType(Type type)
        {
            return type.IsPrimitive || type.IsEnum || type == typeof(string)
                || type == typeof(DateTime) || type == typeof(decimal) || type == typeof(Guid);
        }

        private void DrawReadOnlyField(string label, string value)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUI.BeginDisabledGroup(true);
            EditorGUILayout.TextField(label, value ?? "(null)");
            EditorGUI.EndDisabledGroup();
            if (GUILayout.Button("Copy", GUILayout.Width(50)))
                GUIUtility.systemCopyBuffer = value ?? "";
            EditorGUILayout.EndHorizontal();
        }

        private bool MatchesSearch(SaveData instance)
        {
            if (string.IsNullOrWhiteSpace(_searchQuery))
                return true;

            var query = _searchQuery.Trim();

            // Match by type name
            if (instance.GetType().Name.Contains(query, StringComparison.OrdinalIgnoreCase))
                return true;

            // Match by FilePath
            if (instance.FilePath != null && instance.FilePath.Contains(query, StringComparison.OrdinalIgnoreCase))
                return true;

            // Match by [Searchable] fields
            var type = instance.GetType();

            var fields = type.GetFields(BindingFlags.Public | BindingFlags.Instance);
            foreach (var field in fields)
            {
                if (field.GetCustomAttribute<SearchableAttribute>() == null) continue;
                var value = field.GetValue(instance)?.ToString();
                if (value != null && value.Contains(query, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            var props = type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
            foreach (var prop in props)
            {
                if (prop.GetCustomAttribute<SearchableAttribute>() == null) continue;
                if (!prop.CanRead) continue;
                try
                {
                    var value = prop.GetValue(instance)?.ToString();
                    if (value != null && value.Contains(query, StringComparison.OrdinalIgnoreCase))
                        return true;
                }
                catch { }
            }

            return false;
        }

        private int GetFilteredCount()
        {
            var instances = SaveData.AllInstances;
            if (instances == null) return 0;

            int count = 0;
            for (int i = 0; i < instances.Count; i++)
            {
                if (instances[i] != null && MatchesSearch(instances[i]))
                    count++;
            }
            return count;
        }
    }
}
