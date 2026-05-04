using System;
using R3;
using TruOS.TrubaseUI.Features.UI;
using UnityEngine;
using UnityEngine.EventSystems;

namespace TruOS.TrubaseUI.Features.Input
{
    public class WidgetInputStealer : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public IInputListener InputListener;

        public void OnPointerEnter(PointerEventData eventData)
        {
            InputManager.Instance.SetInputListener(InputListener);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            
        }

    }
}