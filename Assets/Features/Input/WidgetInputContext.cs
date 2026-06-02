using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace TruOS.Features.Input
{
    public class WidgetInputContext : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public InputListener InputListener { get; private set; }

        private void Awake()
        {
            InputListener = new InputListener();
        }

        public void Subscribe(AppInput input, Action callback)
            => InputListener.Subscribe(input, callback);

        public void Unsubscribe(AppInput input, Action callback)
            => InputListener.Unsubscribe(input, callback);

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (InputManager.Instance)
                InputManager.Instance.SetInputListener(InputListener);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (InputManager.Instance)
                InputManager.Instance.ClearInputListener(InputListener);
        }

        private void OnDisable()
        {
            if (InputManager.Instance)
                InputManager.Instance.ClearInputListener(InputListener);
        }

        private void OnDestroy()
        {
            if (InputManager.Instance)
                InputManager.Instance.ClearInputListener(InputListener);
        }
    }
}
