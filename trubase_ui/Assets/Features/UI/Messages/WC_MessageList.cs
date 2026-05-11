using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace TruOS.Features.UI.Messages
{
    /// <summary>
    /// Reusable widget that displays a list of messages (info, warnings, errors).
    /// Messages are instantiated as prefab instances under a parent RectTransform.
    /// </summary>
    public class WC_MessageList : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Content")]
        [SerializeField] private RectTransform _contentParent;
        [SerializeField] private WC_MessageItem _messageItemPrefab;

        [Header("Empty State")]
        [SerializeField] private TMP_Text _emptyLabel;

        [Header("Controls")]
        [SerializeField] private Button _clearAllButton;

        [Header("Supported/Unsupported")]
        [SerializeField] private GameObject _contentRoot;
        [SerializeField] private GameObject _unsupportedRoot;
        [SerializeField] private TMP_Text _unsupportedLabel;

        #endregion

        #region Private Fields

        private readonly Dictionary<string, WC_MessageItem> _activeMessages = new Dictionary<string, WC_MessageItem>();

        #endregion

        #region Public Properties

        /// <summary>Number of currently displayed messages.</summary>
        public int MessageCount => _activeMessages.Count;

        /// <summary>Whether any messages are currently displayed.</summary>
        public bool HasMessages => _activeMessages.Count > 0;

        #endregion

        #region Events

        /// <summary>Fired when the user clicks "Clear All".</summary>
        public event Action OnClearAllRequested;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            if (_clearAllButton != null)
                _clearAllButton.onClick.AddListener(() => OnClearAllRequested?.Invoke());

            UpdateEmptyState();
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Add or update a message. If a message with this code exists, it is replaced.
        /// </summary>
        public void AddMessage(MessageType type, string code, string message)
        {
            if (_activeMessages.ContainsKey(code))
                RemoveMessage(code);

            if (_messageItemPrefab == null || _contentParent == null) return;

            WC_MessageItem item = Instantiate(_messageItemPrefab, _contentParent);
            item.Setup(type, code, message);
            _activeMessages[code] = item;

            UpdateEmptyState();
        }

        /// <summary>
        /// Remove a specific message by code.
        /// </summary>
        public void RemoveMessage(string code)
        {
            if (!_activeMessages.TryGetValue(code, out WC_MessageItem item)) return;

            _activeMessages.Remove(code);
            if (item != null) Destroy(item.gameObject);

            UpdateEmptyState();
        }

        /// <summary>
        /// Remove all messages of a specific type.
        /// </summary>
        public void ClearByType(MessageType type)
        {
            List<string> toRemove = _activeMessages
                .Where(kv => kv.Value.Type == type)
                .Select(kv => kv.Key)
                .ToList();

            foreach (string code in toRemove)
                RemoveMessage(code);
        }

        /// <summary>
        /// Remove all messages.
        /// </summary>
        public void ClearAll()
        {
            foreach (WC_MessageItem item in _activeMessages.Values)
            {
                if (item != null) Destroy(item.gameObject);
            }

            _activeMessages.Clear();
            UpdateEmptyState();
        }

        /// <summary>
        /// Mark this widget as supported or unsupported.
        /// </summary>
        public void SetSupported(bool supported, string reason = "Not supported")
        {
            if (_contentRoot != null) _contentRoot.SetActive(supported);
            if (_unsupportedRoot != null) _unsupportedRoot.SetActive(!supported);
            if (_unsupportedLabel != null) _unsupportedLabel.text = reason;
        }

        #endregion

        #region Private Methods

        private void UpdateEmptyState()
        {
            if (_emptyLabel != null)
                _emptyLabel.gameObject.SetActive(!HasMessages);
        }

        #endregion
    }
}