using UnityEngine;

namespace TruOS.Features.AppData
{
    [CreateAssetMenu(fileName = "New Brand", menuName = "TruOS/Brands/Brand")]
    public class SO_Brand : ScriptableObject
    {
        [SerializeField] private Sprite _icon;
        public Sprite Icon => _icon;
        [SerializeField] private string _name;
        public string Name => _name;
        [SerializeField] private BrandCategory[] _categories;
        public BrandCategory[] Categories => _categories;

        [System.Serializable]
        public class BrandCategory
        {
            [SerializeField] private SO_Category _category;
            public SO_Category Category => _category;
            [SerializeField] private Product[] _products;
            public Product[] Products => _products;

            [System.Serializable]
            public class Product
            {
                [SerializeField] private Sprite _icon;
                public Sprite Icon => _icon;
                [SerializeField] private string _name;
                public string Name => _name;
                [SerializeField] private string _description;
                public string Description => _description;
            }
        }
    }
}
