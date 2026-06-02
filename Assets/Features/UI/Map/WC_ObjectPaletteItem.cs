using R3;
using TMPro;
using TruOS.Features.AppData;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TruOS.Features.UI.Map
{
    public class WC_ObjectPaletteItem : MonoBehaviour
    {
        [Header("UI")]
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private Image _iconImage;
        [SerializeField] private TMP_Text _productCountText;
        [SerializeField] private TMP_Text _descriptionText;

        public UnityAction<bool> OnSelectionUpdated;

        private SO_Category _category;
        public SO_Category Category => _category;

        private Image _backgroundImage;
        private Color _defaultColor;

        private void Awake()
        {
            _backgroundImage = GetComponent<Image>();
            if (_backgroundImage) _defaultColor = _backgroundImage.color;
        }

        void Start()
        {
            Button button = GetComponent<Button>();
            if (button)
            {
                button.onClick.AddListener(() => OnSelectionUpdated?.Invoke(true));
            }
        }

        public void SetSelected(bool selected)
        {
            if (_backgroundImage) _backgroundImage.color = selected ? new Color(0f, 149f / 255f, 1f) : _defaultColor;
        }

        public void Initialize(SO_Brand brand)
        {
            _titleText.text = brand.Name;
            _iconImage.sprite = brand.Icon;
        }

        public void Initialize(SO_Brand.BrandCategory brandCategory)
        {
            _titleText.text = brandCategory.Category.Name;
            _iconImage.sprite = brandCategory.Category.Icon;
            _productCountText.text = (brandCategory.Products != null ? brandCategory.Products.Length : 0).ToString();
        }

        public void Initialize(SO_Brand.BrandCategory.Product product, SO_Category category)
        {
            _titleText.text = product.Name;
            _iconImage.sprite = product.Icon;
            _descriptionText.text = product.Description;
            _category = category;
        }
    }
}