using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace TruOS.Utilities.UI.Listing
{
    [System.Serializable]
    public class WC_Lister<T> where T : Component
    {
        #region Serialized Fields
        [Header("Lister")]
        [SerializeField] private ItemParentType _itemParentType;
        [SerializeField] private ScrollRect _scrollRect;
        [SerializeField] private Transform _itemParentT;
        [SerializeField] private T _itemPrefab;

        [Header("Cache")]
        private readonly List<T> _items = new();
        #endregion

        #region Public Properties
        public int ItemCount { get; private set; } = 0;
        #endregion

        #region Private Fields
        private bool _isInitialized;
        private UnityAction<T, int> _lastSetupCallback;
        private Func<T, bool> _filter;
        #endregion

        #region Public API
        /// <summary>
        /// Adds the specified number of items without removing the existing ones.
        /// </summary>
        /// <param name="itemCount"></param>
        /// <param name="SetupItem"></param>
        public void Add(int itemCount, UnityAction<T, int> SetupItem)
        {
            if (!_isInitialized)
            {
                _isInitialized = true;
            }

            int startIndex = ItemCount;
            ItemCount += itemCount;
            _lastSetupCallback = SetupItem;

            for (int i = startIndex; i < ItemCount; i++)
            {
                T item;
                if (i < _items.Count)
                {
                    item = _items[i];
                }
                else
                {
                    item = InstantiateItem();
                }
                SetupItem?.Invoke(item, i);

                // Apply filter if set
                bool isVisible = _filter == null || _filter(item);
                SetItemActive(item, isVisible);
            }
        }

        /// <summary>
        /// Removes existing items and creates new ones as needed to match the specified count. Calls SetupItem for each item.
        /// </summary>
        /// <param name="itemCount"></param>
        /// <param name="SetupItem"></param>
        public void Set(int itemCount, UnityAction<T, int> SetupItem)
        {
            if (!_isInitialized)
            {
                _isInitialized = true;
            }

            ItemCount = itemCount;
            _lastSetupCallback = SetupItem;

            for (int i = 0; i < itemCount; i++)
            {
                T item;
                if (i < _items.Count)
                {
                    item = _items[i];
                }
                else
                {
                    item = InstantiateItem();
                }
                SetupItem?.Invoke(item, i);

                // Apply filter if set
                bool isVisible = _filter == null || _filter(item);
                SetItemActive(item, isVisible);
            }
            // Deactivate extra items
            for (int i = itemCount; i < _items.Count; i++)
            {
                SetItemActive(_items[i], false);
            }
        }

        /// <summary>
        /// Clears all items.
        /// </summary>
        public void Clear()
        {
            _lastSetupCallback = null;
            for (int i = 0; i < _items.Count; i++)
            {
                SetItemActive(_items[i], false);
            }
        }

        /// <summary>
        /// Sets the filter predicate. Pass null to clear filter.
        /// Automatically refreshes the view.
        /// </summary>
        public void SetFilter(Func<T, bool> filter)
        {
            _filter = filter;

            if (_lastSetupCallback == null) return;

            // Re-apply visibility based on filter
            for (int i = 0; i < ItemCount && i < _items.Count; i++)
            {
                bool isVisible = _filter == null || _filter(_items[i]);
                SetItemActive(_items[i], isVisible);
            }
        }

        /// <summary>
        /// Scrolls to the item at the specified index. Only valid when the parent is a ScrollView.
        /// </summary>
        public void ScrollTo(int index)
        {
            if (_itemParentType != ItemParentType.ScrollView) return;
            if (index < 0 || index >= _items.Count || !_items[index].gameObject.activeSelf)
                return;

            RectTransform itemRect = _items[index].GetComponent<RectTransform>();
            RectTransform contentRect = _scrollRect.content;
            RectTransform viewportRect = _scrollRect.viewport;

            float itemTop = -itemRect.anchoredPosition.y;
            float viewportHeight = viewportRect.rect.height;
            float contentHeight = contentRect.rect.height;

            // Calculate target scroll position to show item at top
            float maxScroll = Mathf.Max(0, contentHeight - viewportHeight);
            float targetScroll = Mathf.Clamp(itemTop, 0, maxScroll);

            contentRect.anchoredPosition = new Vector2(contentRect.anchoredPosition.x, targetScroll);
        }

        public bool TryGet(int index, out T item)
        {
            if (index >= 0 && index < _items.Count)
            {
                item = _items[index];
                return true;
            }
            item = null;
            return false;
        }

        public void ForEach(Action<T, int> action)
        {
            for (int i = 0; i < ItemCount && i < _items.Count; i++)
            {
                action?.Invoke(_items[i], i);
            }
        }
        #endregion

        #region Private Methods
        private void SetItemActive(T item, bool isActive)
        {
            item.gameObject.SetActive(isActive);
        }

        private T InstantiateItem()
        {
            Transform parent = _itemParentType == ItemParentType.ScrollView ? _scrollRect.content : _itemParentT;
            T newItem = UnityEngine.Object.Instantiate(_itemPrefab, parent).GetComponent<T>();
            _items.Add(newItem);
            return newItem;
        }
        #endregion

        #region Types
        private enum ItemParentType
        {
            ScrollView,
            Transform
        }
        #endregion
    }
}