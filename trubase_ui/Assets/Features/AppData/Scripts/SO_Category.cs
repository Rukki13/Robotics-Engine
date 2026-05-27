using UnityEngine;

namespace TruOS.Features.AppData
{
    [CreateAssetMenu(fileName = "New Category", menuName = "TruOS/Brands/Category")]
    public class SO_Category : ScriptableObject
    {
        [SerializeField] private Sprite _icon;
        public Sprite Icon => _icon;
        [SerializeField] private string _name;
        public string Name => _name;
    }
}
