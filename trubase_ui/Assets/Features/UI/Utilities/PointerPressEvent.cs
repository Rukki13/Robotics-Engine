using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;

namespace TruOS.TrubaseUI.Features.UI.Utilities
{
    /// <summary>
    /// Lightweight listener that forwards pointer down and pointer up events.
    /// Attach to any Graphic (Image, etc.) that should act as a press handle.
    /// </summary>
    public class PointerPressEvent : MonoBehaviour,
        IPointerDownHandler, IPointerUpHandler
    {
        private UnityAction<PointerEventData> _onPointerDownT;
        private UnityAction<PointerEventData> _onPointerUpT;
        private UnityAction _onPointerDown;
        private UnityAction _onPointerUp;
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
                    OnPointerUp(_pointerEventData);
            }
        }
        #endregion

        #region Public Methods
        public void SubscribeOnPointerDown(UnityAction<PointerEventData> callback)
        {
            _onPointerDownT += callback;
            if (_pointerEventData != null)
                callback.Invoke(_pointerEventData);
        }
        public void UnsubscribeOnPointerDown(UnityAction<PointerEventData> callback) => _onPointerDownT -= callback;

        public void SubscribeOnPointerDown(UnityAction callback)
        {
            _onPointerDown += callback;
            if (_pointerEventData != null)
                callback.Invoke();
        }
        public void UnsubscribeOnPointerDown(UnityAction callback) => _onPointerDown -= callback;

        public void SubscribeOnPointerUp(UnityAction<PointerEventData> callback)
        {
            _onPointerUpT += callback;
            if (_pointerEventData != null)
                callback.Invoke(_pointerEventData);
        }
        public void UnsubscribeOnPointerUp(UnityAction<PointerEventData> callback) => _onPointerUpT -= callback;

        public void SubscribeOnPointerUp(UnityAction callback)
        {
            _onPointerUp += callback;
            if (_pointerEventData != null)
                callback.Invoke();
        }
        public void UnsubscribeOnPointerUp(UnityAction callback) => _onPointerUp -= callback;

        public void OnPointerDown(PointerEventData eventData)
        {
            _pointerEventData = eventData;
            _onPointerDownT?.Invoke(eventData);
            _onPointerDown?.Invoke();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _pointerEventData = null;
            _onPointerUpT?.Invoke(eventData);
            _onPointerUp?.Invoke();
        }
        #endregion
    }
}
