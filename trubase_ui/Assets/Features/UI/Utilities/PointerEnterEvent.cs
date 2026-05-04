using System;
using R3;
using TruOS.Shared.Features.Utilities.R3;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;

namespace TruOS.TrubaseUI.Features.UI
{
    /// <summary>
    /// Lightweight listener that forwards pointer down and pointer up events.
    /// Attach to any Graphic (Image, etc.) that should act as a press handle.
    /// </summary>
    public class PointerEnterEvent : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler
    {
        public readonly Subject<PointerEventData> onPointerEnter = new();
        public readonly Subject<PointerEventData> onPointerExit = new();

        private PointerEventData _pointerEventData;
        private bool _isInteractable = true;

        #region Public Properties
        public bool IsInteractable
        {
            get => _isInteractable;
            set
            {
                _isInteractable = value;
                if (_pointerEventData != null && !_isInteractable)
                    OnPointerExit(_pointerEventData);
            }
        }
        #endregion

        #region Unity Lifecycle
        protected void OnDestroy()
        {
            onPointerEnter.Dispose();
            onPointerExit.Dispose();
        }
        #endregion

        #region Public Methods
        public virtual void OnPointerEnter(PointerEventData eventData)
        {
            if (!_isInteractable) return;
            _pointerEventData = eventData;
            onPointerEnter.OnNext(eventData);
        }

        public virtual void OnPointerExit(PointerEventData eventData)
        {
            _pointerEventData = null;
            onPointerExit.OnNext(eventData);
        }
        #endregion
    }
}
