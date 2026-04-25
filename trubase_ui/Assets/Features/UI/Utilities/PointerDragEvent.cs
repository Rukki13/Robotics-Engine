using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace TruOS.TrubaseUI.Features.UI
{
    /// <summary>
    /// Lightweight listener that forwards pointer drag events.
    /// Attach to any Graphic (Image, etc.) that should act as a drag handle.
    /// </summary>
    public class PointerDragEvent : MonoBehaviour,
        IPointerDownHandler, IPointerUpHandler,
        IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public event Action<PointerEventData> OnDragBegin;
        public event Action<PointerEventData> OnDragging;
        public event Action<PointerEventData> OnDragEnd;
        public event Action<PointerEventData> OnClick;

        private bool _dragged;

        public void OnPointerDown(PointerEventData eventData) => _dragged = false;

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!_dragged)
                OnClick?.Invoke(eventData);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            _dragged = true;
            OnDragBegin?.Invoke(eventData);
        }

        public void OnDrag(PointerEventData eventData) => OnDragging?.Invoke(eventData);
        public void OnEndDrag(PointerEventData eventData) => OnDragEnd?.Invoke(eventData);
    }
}
