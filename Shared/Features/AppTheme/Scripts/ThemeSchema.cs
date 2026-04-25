using System;
using System.Collections.Generic;
using UnityEngine;

namespace TruOS.TrubaseUI.Features.AppTheme
{
    /// <summary>
    /// Defines the "contract" for themes: which named keys exist, grouped by value type.
    /// All Theme instances should provide values for every key listed here.
    /// </summary>
    [CreateAssetMenu(menuName = "TruOS/App Theme/Theme Schema", fileName = "ThemeSchema")]
    public class ThemeSchema : ScriptableObject
    {
        [SerializeField] private List<string> colorKeys = new();
        [SerializeField] private List<string> spriteKeys = new();
        [SerializeField] private List<string> materialKeys = new();

        public IReadOnlyList<string> ColorKeys => colorKeys;
        public IReadOnlyList<string> SpriteKeys => spriteKeys;
        public IReadOnlyList<string> MaterialKeys => materialKeys;

        public bool HasColorKey(string key) => colorKeys.Contains(key);
        public bool HasSpriteKey(string key) => spriteKeys.Contains(key);
        public bool HasMaterialKey(string key) => materialKeys.Contains(key);

        public bool AddColorKey(string key)
        {
            if (string.IsNullOrEmpty(key) || colorKeys.Contains(key)) return false;
            colorKeys.Add(key);
            return true;
        }

        public bool AddSpriteKey(string key)
        {
            if (string.IsNullOrEmpty(key) || spriteKeys.Contains(key)) return false;
            spriteKeys.Add(key);
            return true;
        }

        public bool AddMaterialKey(string key)
        {
            if (string.IsNullOrEmpty(key) || materialKeys.Contains(key)) return false;
            materialKeys.Add(key);
            return true;
        }

        public bool RemoveColorKey(string key) => colorKeys.Remove(key);
        public bool RemoveSpriteKey(string key) => spriteKeys.Remove(key);
        public bool RemoveMaterialKey(string key) => materialKeys.Remove(key);
    }
}
