using System;
using System.Collections.Generic;
using UnityEngine;

namespace TruOS.TrubaseUI.Features.DraggableWidgets
{
    /// <summary>
    /// Project-wide drag-and-drop configuration. Referenced via Project Settings > TruOS > Draggable Widgets.
    /// Included in builds via PlayerSettings preloaded assets.
    /// </summary>
    public class DraggableWidgetsSettings : ScriptableObject
    {
        [Serializable]
        public class CompatibilityRule
        {
            [SerializeField] private string areaTag;
            [SerializeField] private List<string> acceptedDraggableTags = new();

            public string AreaTag
            {
                get => areaTag;
                set => areaTag = value;
            }

            public List<string> AcceptedDraggableTags => acceptedDraggableTags;
        }

        [SerializeField] private List<string> tags = new();
        [SerializeField] private List<CompatibilityRule> rules = new();

        public IReadOnlyList<string> Tags => tags;
        public IReadOnlyList<CompatibilityRule> Rules => rules;

        public bool HasTag(string tag) => !string.IsNullOrEmpty(tag) && tags.Contains(tag);

        public bool AddTag(string tag)
        {
            if (string.IsNullOrEmpty(tag) || tags.Contains(tag)) return false;
            tags.Add(tag);
            return true;
        }

        public bool RemoveTag(string tag)
        {
            if (!tags.Remove(tag)) return false;
            // Cascade: drop the tag from any rule that referenced it.
            for (int i = rules.Count - 1; i >= 0; i--)
            {
                if (rules[i].AreaTag == tag)
                {
                    rules.RemoveAt(i);
                    continue;
                }
                rules[i].AcceptedDraggableTags.Remove(tag);
            }
            return true;
        }

        /// <summary>
        /// Returns true if any tag in <paramref name="areaTags"/> is compatible with any tag in
        /// <paramref name="draggableTags"/> per the configured rules.
        /// </summary>
        public bool IsCompatible(IReadOnlyList<string> areaTags, IReadOnlyList<string> draggableTags)
        {
            if (areaTags == null || draggableTags == null) return false;
            if (areaTags.Count == 0 || draggableTags.Count == 0) return false;

            for (int r = 0; r < rules.Count; r++)
            {
                var rule = rules[r];
                if (!Contains(areaTags, rule.AreaTag)) continue;

                var accepted = rule.AcceptedDraggableTags;
                for (int a = 0; a < accepted.Count; a++)
                {
                    if (Contains(draggableTags, accepted[a])) return true;
                }
            }
            return false;
        }

        private static bool Contains(IReadOnlyList<string> list, string value)
        {
            for (int i = 0; i < list.Count; i++)
                if (list[i] == value) return true;
            return false;
        }

        private static DraggableWidgetsSettings s_Instance;

        public static DraggableWidgetsSettings Instance
        {
            get
            {
                if (s_Instance == null)
                    s_Instance = FindInstance();
                return s_Instance;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            s_Instance = FindInstance();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            s_Instance = null;
        }

        private static DraggableWidgetsSettings FindInstance()
        {
            // Preloaded assets are loaded into memory at startup.
            // FindObjectsOfTypeAll searches all loaded assets including preloaded ones.
            var all = Resources.FindObjectsOfTypeAll<DraggableWidgetsSettings>();
            return all.Length > 0 ? all[0] : null;
        }

#if UNITY_EDITOR
        // Editor-only: allows the settings provider to assign the instance directly.
        public static void SetInstanceEditor(DraggableWidgetsSettings instance)
        {
            s_Instance = instance;
        }
#endif
    }
}
