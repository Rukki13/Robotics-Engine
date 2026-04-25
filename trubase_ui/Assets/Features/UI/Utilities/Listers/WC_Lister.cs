using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MyProject.Utilities.UI.Listing
{
    [System.Serializable]
    public class WC_Lister<T> where T : Component
    {
        [SerializeField] private ScrollRect _scrollRect;
        [SerializeField] private T _itemPrefab;

        [Header("Cache")]
        private readonly List<T> _items = new();

        private bool _isInitialized;
        private int _lastItemCount;
        private UnityAction<T, int> _lastSetupCallback;
        private Func<T, bool> _filter;

        #region Public API

        public void Show(int itemCount, UnityAction<T, int> SetupItem)
        {
            if (!_isInitialized)
            {
                _isInitialized = true;
            }

            _lastItemCount = itemCount;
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
        /// Sets the filter predicate. Pass null to clear filter.
        /// Automatically refreshes the view.
        /// </summary>
        public void SetFilter(Func<T, bool> filter)
        {
            _filter = filter;

            if (_lastSetupCallback == null) return;

            // Re-apply visibility based on filter
            for (int i = 0; i < _lastItemCount && i < _items.Count; i++)
            {
                bool isVisible = _filter == null || _filter(_items[i]);
                SetItemActive(_items[i], isVisible);
            }
        }

        /// <summary>
        /// Scrolls to the item at the specified index.
        /// </summary>
        public void ScrollTo(int index)
        {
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

        public void Hide()
        {
            for (int i = 0; i < _items.Count; i++)
            {
                SetItemActive(_items[i], false);
            }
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

        #endregion

        #region Private Methods

        private void SetItemActive(T item, bool isActive)
        {
            item.gameObject.SetActive(isActive);
        }

        private T InstantiateItem()
        {
            T newItem = UnityEngine.Object.Instantiate(_itemPrefab, _scrollRect.content).GetComponent<T>();
            _items.Add(newItem);
            return newItem;
        }

        #endregion
    }
}