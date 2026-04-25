using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace TruOS.UI.Utilities.Messages
{
    /// <summary>
    /// Severity level for a message entry.
    /// </summary>
    public enum MessageType
    {
        /// <summary>Informational message.</summary>
        Info,
        /// <summary>Non-critical warning.</summary>
        Warning,
        /// <summary>Critical error.</summary>
        Error
    }

    /// <summary>
    /// UI controller for a single message entry in a message list.
    /// Adapts its visuals (icon, color) based on the message type.
    /// </summary>
    public class WC_MessageItem : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Labels")]
        [SerializeField] private TMP_Text _codeLabel;
        [SerializeField] private TMP_Text _messageLabel;
        [SerializeField] private TMP_Text _timestampLabel;

        [Header("Type Visuals")]
        [SerializeField] private Image _typeIcon;
        [SerializeField] private Image _background;

        [Header("Icons Per Type")]
        [SerializeField] private Sprite _infoIcon;
        [SerializeField] private Sprite _warningIcon;
        [SerializeField] private Sprite _errorIcon;

        [Header("Colors Per Type")]
        [SerializeField] private Color _infoColor = new Color(0.2f, 0.6f, 1f);
        [SerializeField] private Color _warningColor = new Color(1f, 0.8f, 0.2f);
        [SerializeField] private Color _errorColor = new Color(1f, 0.3f, 0.3f);
        [SerializeField] private Color _infoBgColor = new Color(0.15f, 0.15f, 0.2f);
        [SerializeField] private Color _warningBgColor = new Color(0.2f, 0.18f, 0.1f);
        [SerializeField] private Color _errorBgColor = new Color(0.25f, 0.1f, 0.1f);

        #endregion

        #region Public Properties

        /// <summary>The unique code identifying this message.</summary>
        public string Code { get; private set; }

        /// <summary>The type of this message.</summary>
        public MessageType Type { get; private set; }

        #endregion

        #region Public Methods

        /// <summary>
        /// Initialize the message item with type, code, and message text.
        /// </summary>
        public void Setup(MessageType type, string code, string message)
        {
            Code = code;
            Type = type;

            if (_codeLabel != null) _codeLabel.text = code;
            if (_messageLabel != null) _messageLabel.text = message;
            if (_timestampLabel != null) _timestampLabel.text = DateTime.Now.ToString("HH:mm:ss");

            ApplyTypeVisuals(type);
        }

        #endregion

        #region Private Methods

        private void ApplyTypeVisuals(MessageType type)
        {
            Sprite icon;
            Color iconColor;
            Color bgColor;

            switch (type)
            {
                case MessageType.Warning:
                    icon = _warningIcon;
                    iconColor = _warningColor;
                    bgColor = _warningBgColor;
                    break;
                case MessageType.Error:
                    icon = _errorIcon;
                    iconColor = _errorColor;
                    bgColor = _errorBgColor;
                    break;
                default:
                    icon = _infoIcon;
                    iconColor = _infoColor;
                    bgColor = _infoBgColor;
                    break;
            }

            if (_typeIcon != null)
            {
                _typeIcon.sprite = icon;
                _typeIcon.color = iconColor;
            }

            if (_background != null)
                _background.color = bgColor;
        }

        #endregion
    }
}