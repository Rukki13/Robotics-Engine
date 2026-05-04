using TMPro;
using TruOS.Utilities.UI.Listing;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace TruOS.TrubaseUI.Features.UI.FloatingMenu
{
    public class WC_FloatingMenu : MonoBehaviour
    {
        [SerializeField] private TMP_InputField _searchBar;
        [SerializeField] private WC_Lister<WC_FloatingMenuItem> _itemLister;
        private ItemData[] _data;

        void Awake()
        {
            _searchBar.onValueChanged.AddListener(UI_OnSearch);
        }

        private void OnDestroy()
        {
            if (_searchBar)
                _searchBar.onValueChanged.RemoveListener(UI_OnSearch);
        }

        public void Initialize(ItemData[] data)
        {
            _data = data;
            _itemLister.Set(data.Length, InitializeItem);
        }

        public void Reset()
        {
            _itemLister.Clear();
            _searchBar.text = string.Empty;
        }

        private void InitializeItem(WC_FloatingMenuItem item, int index)
        {
            item.Initialize(index, _data[index]);
        }

        public void UI_OnSearch(string searchString)
        {
            _itemLister.SetFilter((item) =>
            {
                return _data[item.Data.Id].Label.Contains(searchString, System.StringComparison.OrdinalIgnoreCase);
            });
        }

        #region Types
        public struct ItemData
        {
            public string Label;
            public Sprite Icon;
            public int Id;
            public UnityAction<int> OnSelected;

            public ItemData(string text, Sprite icon, int id, UnityAction<int> onClick)
            {
                Label = text;
                Icon = icon;
                Id = id;
                OnSelected = onClick;
            }
        }
        #endregion
    }
}