using System;
using System.Collections.Generic;
using UnityEngine;

namespace TruOS.TrubaseUI.Features.AppTheme
{
    [Serializable]
    public struct NamedColor
    {
        public string key;
        public Color color;
    }

    [Serializable]
    public struct NamedSprite
    {
        public string key;
        public Sprite sprite;
    }

    [Serializable]
    public struct NamedMaterial
    {
        public string key;
        public Material material;
    }

    /// <summary>
    /// A theme instance providing concrete values for each key defined in a ThemeSchema.
    /// Builds runtime dictionaries on load for O(1) lookups.
    /// </summary>
    [CreateAssetMenu(menuName = "TruOS/App Theme/Theme", fileName = "Theme")]
    public class Theme : ScriptableObject
    {
        public string themeName;

        [SerializeField] private List<NamedColor> colors = new();
        [SerializeField] private List<NamedSprite> sprites = new();
        [SerializeField] private List<NamedMaterial> materials = new();

        private Dictionary<string, Color> _colorMap;
        private Dictionary<string, Sprite> _spriteMap;
        private Dictionary<string, Material> _materialMap;

        public IReadOnlyList<NamedColor> Colors => colors;
        public IReadOnlyList<NamedSprite> Sprites => sprites;
        public IReadOnlyList<NamedMaterial> Materials => materials;

        public void Initialize()
        {
            _colorMap = new Dictionary<string, Color>(colors.Count);
            foreach (var entry in colors)
                _colorMap[entry.key] = entry.color;

            _spriteMap = new Dictionary<string, Sprite>(sprites.Count);
            foreach (var entry in sprites)
                _spriteMap[entry.key] = entry.sprite;

            _materialMap = new Dictionary<string, Material>(materials.Count);
            foreach (var entry in materials)
                _materialMap[entry.key] = entry.material;
        }

        private void OnEnable() => Initialize();

        public bool TryGetColor(string key, out Color color)
        {
            if (_colorMap == null) Initialize();
            return _colorMap.TryGetValue(key, out color);
        }

        public bool TryGetSprite(string key, out Sprite sprite)
        {
            if (_spriteMap == null) Initialize();
            return _spriteMap.TryGetValue(key, out sprite);
        }

        public bool TryGetMaterial(string key, out Material material)
        {
            if (_materialMap == null) Initialize();
            return _materialMap.TryGetValue(key, out material);
        }

        public void SetColor(string key, Color value)
        {
            for (int i = 0; i < colors.Count; i++)
            {
                if (colors[i].key == key)
                {
                    colors[i] = new NamedColor { key = key, color = value };
                    _colorMap ??= new Dictionary<string, Color>();
                    _colorMap[key] = value;
                    return;
                }
            }
            colors.Add(new NamedColor { key = key, color = value });
            _colorMap ??= new Dictionary<string, Color>();
            _colorMap[key] = value;
        }

        public void SetSprite(string key, Sprite value)
        {
            for (int i = 0; i < sprites.Count; i++)
            {
                if (sprites[i].key == key)
                {
                    sprites[i] = new NamedSprite { key = key, sprite = value };
                    _spriteMap ??= new Dictionary<string, Sprite>();
                    _spriteMap[key] = value;
                    return;
                }
            }
            sprites.Add(new NamedSprite { key = key, sprite = value });
            _spriteMap ??= new Dictionary<string, Sprite>();
            _spriteMap[key] = value;
        }

        public void SetMaterial(string key, Material value)
        {
            for (int i = 0; i < materials.Count; i++)
            {
                if (materials[i].key == key)
                {
                    materials[i] = new NamedMaterial { key = key, material = value };
                    _materialMap ??= new Dictionary<string, Material>();
                    _materialMap[key] = value;
                    return;
                }
            }
            materials.Add(new NamedMaterial { key = key, material = value });
            _materialMap ??= new Dictionary<string, Material>();
            _materialMap[key] = value;
        }

        public void RemoveColor(string key)
        {
            colors.RemoveAll(e => e.key == key);
            _colorMap?.Remove(key);
        }

        public void RemoveSprite(string key)
        {
            sprites.RemoveAll(e => e.key == key);
            _spriteMap?.Remove(key);
        }

        public void RemoveMaterial(string key)
        {
            materials.RemoveAll(e => e.key == key);
            _materialMap?.Remove(key);
        }
    }
}
