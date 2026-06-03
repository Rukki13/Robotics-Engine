using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TruOS.Features.Utilities.Logging;
using TruOS.Features.Input;
using UnityEngine.InputSystem;
using TruOS.Features.AppData;
using TruOS.Features.UI.FloatingMenu;
using TruOS.Utilities.UI.Listing;
using System.Collections.Generic;

namespace TruOS.Features.UI.Map
{
    public class WC_ObjectPalette : MonoBehaviour
    {
        #region Serialized Fields
        [SerializeField] private GameObject _widget;
        [SerializeField] private GameObject _brandPanel;
        [SerializeField] private WC_Lister<WC_ObjectPaletteItem> _brandLister;
        [SerializeField] private GameObject _categoryPanel;
        [SerializeField] private WC_Lister<WC_ObjectPaletteItem> _categoryLister;
        [SerializeField] private GameObject _objectPanel;
        [SerializeField] private WC_Lister<WC_ObjectPaletteItem> _ProductLister;
        [SerializeField] private GameObject _filterPanel;
        [SerializeField] private WC_Lister<WC_ObjectPaletteItem> _filterLister;

        [Header("Search")]
        [SerializeField] private TMP_InputField _searchBar;

        [Header("Category Filters")]
        [SerializeField] private CategoryFilterButton[] _categoryFilterButtons;

        [Header("Logging")]
        [SerializeField] private MyLogger<SC_Map> _logger;
        #endregion

        [System.Serializable]
        private struct CategoryFilterButton
        {
            [SerializeField] public Button button;
            [SerializeField] public SO_Category category;
        }

        #region Private Fields

        private readonly InputListener _listener = new();
        private static readonly AppInput _echap = new("Echap", new KeyChord(Key.Escape));

        private WC_ObjectPaletteItem _selectedBrandItem;
        private WC_ObjectPaletteItem _selectedCategoryItem;
        private WC_ObjectPaletteItem _selectedProductItem;

        private Button _activeFilterButton;
        private Color _activeFilterDefaultColor;

        #endregion
        private void Awake()
        {
            _listener.Subscribe(_echap, Input_Escape);
            foreach (var filter in _categoryFilterButtons)
            {
                var captured = filter;
                var defaultColor = captured.button.image.color;
                captured.button.onClick.AddListener(() =>
                {
                    if (_activeFilterButton == captured.button)
                    {
                        captured.button.image.color = defaultColor;
                        _activeFilterButton = null;
                        _filterPanel.SetActive(false);
                        _brandPanel.SetActive(true);
                    }
                    else
                    {
                        if (_activeFilterButton != null)
                            _activeFilterButton.image.color = _activeFilterDefaultColor;
                        _activeFilterButton = captured.button;
                        _activeFilterDefaultColor = defaultColor;
                        captured.button.image.color = Color.white;
                        UI_OnCategoryFilter(captured.category);
                    }
                });
            }
        }

        void Start()
        {
            // Create a menu for brands 
            SO_Brand[] brands = AppStaticData.Instance.brand.List;
            if (brands == null || brands.Length == 0)
                return;

            _categoryPanel.SetActive(false);
            _objectPanel.SetActive(false);
            _filterPanel.SetActive(false);

            _searchBar.onValueChanged.AddListener(UI_OnSearch);

            _brandLister.Set(brands.Length, (item, index) =>
            {
                item.Initialize(brands[index]);
                item.SetSelected(false);
                item.OnSelectionUpdated += (isSelected) =>
                {
                    if (!isSelected) return;
                    _selectedBrandItem?.SetSelected(false);
                    _selectedBrandItem = item;
                    item.SetSelected(true);
                    UI_OnBrandSelected(index);
                };
            });
        }

        private void OnEnable()
        {
            _logger.Log("Entered Object palette!");
            if (InputManager.Instance)
                InputManager.Instance.SetInputListener(_listener);
        }

        private void OnDisable()
        {
            _logger.Log("Exited Object Palette!");

            if (InputManager.Instance)
                InputManager.Instance.ClearInputListener(_listener);
        }


        #region Event Handlers
        private void Input_Escape()
        {
            _logger.Log("Pressed Echap");
            _widget.SetActive(false);
        }

        private void UI_OnBrandSelected(int index)
        {
            SO_Brand brand = AppStaticData.Instance.brand.List[index];
            SO_Brand.BrandCategory[] brandCategories = brand.Categories;
            _objectPanel.SetActive(false);

            if (brandCategories == null || brandCategories.Length == 0)
            {
                _categoryPanel.SetActive(false);
                return;
            }

            _categoryPanel.SetActive(true);
            _selectedCategoryItem?.SetSelected(false);
            _selectedCategoryItem = null;
            _selectedProductItem?.SetSelected(false);
            _selectedProductItem = null;
            _categoryLister.Set(brandCategories.Length, (item, catIndex) =>
            {
                item.Initialize(brandCategories[catIndex]);
                item.SetSelected(false);
                item.OnSelectionUpdated += (isSelected) =>
                {
                    if (!isSelected) return;
                    _selectedCategoryItem?.SetSelected(false);
                    _selectedCategoryItem = item;
                    item.SetSelected(true);
                    UI_OnCategorySelected(catIndex, brandCategories);
                };
            });
        }

        private void UI_OnCategorySelected(int index, SO_Brand.BrandCategory[] categories)
        {
            SO_Brand.BrandCategory bc = categories[index];
            if (bc.Products == null || bc.Products.Length == 0)
            {
                _objectPanel.SetActive(false);
                return;
            }

            _selectedProductItem?.SetSelected(false);
            _selectedProductItem = null;
            _objectPanel.SetActive(true);
            _ProductLister.SetFilter(null);
            _ProductLister.Set(bc.Products.Length, (item, i) =>
            {
                item.Initialize(bc.Products[i], bc.Category);
                item.SetSelected(false);
                item.OnSelectionUpdated += (isSelected) =>
                {
                    if (!isSelected) return;
                    _selectedProductItem?.SetSelected(false);
                    _selectedProductItem = item;
                    item.SetSelected(true);
                };
            });
        }

        private void UI_OnSearch(string query)
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                _filterPanel.SetActive(false);
                _brandPanel.SetActive(true);
                return;
            }

            string q = query.ToLowerInvariant();
            var results = new List<(SO_Brand.BrandCategory.Product product, SO_Category category)>();

            foreach (var brand in AppStaticData.Instance.brand.List)
            {
                if (brand.Categories == null) continue;
                foreach (var bc in brand.Categories)
                {
                    if (bc.Products == null) continue;
                    bool categoryMatch = bc.Category != null && bc.Category.Name.ToLowerInvariant().Contains(q);
                    foreach (var p in bc.Products)
                    {
                        if (categoryMatch || p.Name.ToLowerInvariant().Contains(q))
                            results.Add((p, bc.Category));
                    }
                }
            }

            _brandPanel.SetActive(false);
            _categoryPanel.SetActive(false);
            _objectPanel.SetActive(false);
            _filterPanel.SetActive(results.Count > 0);

            if (results.Count > 0)
                _filterLister.Set(results.Count, (item, i) => item.Initialize(results[i].product, results[i].category));
        }

        private void UI_OnCategoryFilter(SO_Category category)
        {
            var pairs = new List<(SO_Brand.BrandCategory.Product product, SO_Category cat)>();
            foreach (var brand in AppStaticData.Instance.brand.List)
            {
                if (brand.Categories == null) continue;
                foreach (var bc in brand.Categories)
                {
                    if (bc.Category != category || bc.Products == null) continue;
                    foreach (var p in bc.Products)
                        pairs.Add((p, category));
                }
            }

            _brandPanel.SetActive(false);
            _categoryPanel.SetActive(false);
            _objectPanel.SetActive(false);

            if (pairs.Count == 0)
            {
                _filterPanel.SetActive(false);
                return;
            }

            _filterPanel.SetActive(true);
            _filterLister.Set(pairs.Count, (item, i) => item.Initialize(pairs[i].product, pairs[i].cat));
        }
        #endregion
    }
}
