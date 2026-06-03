using System.Collections.Generic;
using TruOS.Features.Features.Utilities.R3;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;

namespace TruOS.Features.Input
{
    [DefaultExecutionOrder(-100)]
    public class InputManager : MonoBehaviourR3
    {
        private static InputManager _instance;

        #region Public Properties
        public static InputManager Instance
        {
            get
            {
                if (_instance) return _instance;
                _instance = FindFirstObjectByType<InputManager>();
                return _instance;
            }
        }

        // Ordered sequence of inputs
        public UnityAction OnInputUpdate;
        #endregion

        private readonly List<InputListener> _listenerStack = new();
        private readonly HashSet<Key> _pressedKeys = new();
        private readonly HashSet<MouseButton> _pressedMouseButtons = new();
        private readonly Dictionary<InputAction, AppInput> _globalActions = new();

        private InputListener CurrentListener
            => _listenerStack.Count > 0 ? _listenerStack[_listenerStack.Count - 1] : null;

        protected override void Initialize()
        {
            if (_instance && _instance != this)
            {
                Destroy(this);
                return;
            }

            _instance = this;
            InputSystem.onEvent += OnInputEvent;
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            InputSystem.onEvent -= OnInputEvent;
            UnregisterAllGlobalActions();

            if (_instance == this)
                _instance = null;
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus) return;
            _pressedKeys.Clear();
            _pressedMouseButtons.Clear();
        }

        #region Focus Stack

        public void SetInputListener(InputListener listener)
        {
            if (_listenerStack.Contains(listener)) return;
            _listenerStack.Add(listener);
        }

        public void ClearInputListener(InputListener listener)
        {
            _listenerStack.Remove(listener);
        }

        #endregion

        #region Global Action Registration

        public void RegisterGlobalAction(AppInput input)
        {
            if (input?.Trigger is not ActionTrigger trigger) return;

            _globalActions[trigger.Action] = input;
            trigger.Action.performed += OnActionPerformed;
            trigger.Action.Enable();
        }

        public void UnregisterGlobalAction(AppInput input)
        {
            if (input?.Trigger is not ActionTrigger trigger) return;

            if (_globalActions.Remove(trigger.Action))
                trigger.Action.performed -= OnActionPerformed;
        }

        private void UnregisterAllGlobalActions()
        {
            foreach (var (action, _) in _globalActions)
                action.performed -= OnActionPerformed;
            _globalActions.Clear();
        }

        private void OnActionPerformed(InputAction.CallbackContext ctx)
        {
            if (!_globalActions.TryGetValue(ctx.action, out var input)) return;
            CurrentListener?.Invoke(input);
        }

        #endregion

        #region Input Event Handling

        private void OnInputEvent(InputEventPtr eventPtr, InputDevice device)
        {
            if (eventPtr.type != StateEvent.Type && eventPtr.type != DeltaStateEvent.Type) return;
            if (device is Keyboard) HandleKeyboardEvent(eventPtr);
            else if (device is Mouse mouse) HandleMouseEvent(eventPtr, mouse);
        }

        private void HandleKeyboardEvent(InputEventPtr eventPtr)
        {
            foreach (InputControl control in eventPtr.EnumerateChangedControls())
            {
                if (control is not KeyControl keyControl) continue;

                Key key = keyControl.keyCode;
                bool isPressed = keyControl.ReadValueFromEvent(eventPtr) > 0.5f;
                bool was = _pressedKeys.Contains(key);

                if (isPressed == was) continue;

                if (isPressed) _pressedKeys.Add(key);
                else _pressedKeys.Remove(key);

                if (!isPressed) continue;

                DispatchKey(key, ComputeModifiers());
            }
        }

        private void HandleMouseEvent(InputEventPtr eventPtr, Mouse mouse)
        {
            bool scrollDispatched = false;

            foreach (InputControl control in eventPtr.EnumerateChangedControls())
            {
                if (!scrollDispatched && (control == mouse.scroll || control.parent == mouse.scroll))
                {
                    scrollDispatched = true;
                    var delta = mouse.scroll.ReadValueFromEvent(eventPtr);
                    if (delta.sqrMagnitude > 0f)
                        DispatchScroll(delta, ComputeModifiers());
                    continue;
                }

                if (control is not ButtonControl buttonControl) continue;

                MouseButton? mb = ResolveMouseButton(mouse, buttonControl);
                if (mb == null) continue;

                bool isPressed = buttonControl.ReadValueFromEvent(eventPtr) > 0.5f;
                bool was = _pressedMouseButtons.Contains(mb.Value);

                if (isPressed == was) continue;

                if (isPressed) _pressedMouseButtons.Add(mb.Value);
                else _pressedMouseButtons.Remove(mb.Value);

                if (!isPressed) continue;

                DispatchMouseButton(mb.Value, ComputeModifiers());
            }
        }
        #endregion

        #region Dispatch
        private void DispatchKey(Key key, ModifierKeys modifiers)
        {
            var listener = CurrentListener;
            if (listener == null) return;

            foreach (var input in listener.RegisteredInputs)
            {
                if (input.Trigger is KeyChord kc && kc.Matches(key, modifiers))
                {
                    listener.Invoke(input);
                    return;
                }
            }
        }

        private void DispatchMouseButton(MouseButton button, ModifierKeys modifiers)
        {
            var listener = CurrentListener;
            if (listener == null) return;

            foreach (var input in listener.RegisteredInputs)
            {
                if (input.Trigger is MouseChord mc && mc.Matches(button, modifiers))
                {
                    listener.Invoke(input);
                    return;
                }
            }
        }

        private void DispatchScroll(Vector2 delta, ModifierKeys modifiers)
        {
            var listener = CurrentListener;
            if (listener == null) return;

            foreach (var input in listener.RegisteredInputs)
            {
                if (input.Trigger is ScrollTrigger st && st.Matches(delta, modifiers))
                {
                    listener.Invoke(input);
                    return;
                }
            }
        }
        #endregion

        #region Helpers
        private ModifierKeys ComputeModifiers()
        {
            var mods = ModifierKeys.None;
            if (_pressedKeys.Contains(Key.LeftCtrl) || _pressedKeys.Contains(Key.RightCtrl)) mods |= ModifierKeys.Ctrl;
            if (_pressedKeys.Contains(Key.LeftAlt) || _pressedKeys.Contains(Key.RightAlt)) mods |= ModifierKeys.Alt;
            if (_pressedKeys.Contains(Key.LeftShift) || _pressedKeys.Contains(Key.RightShift)) mods |= ModifierKeys.Shift;
            return mods;
        }

        private static MouseButton? ResolveMouseButton(Mouse mouse, ButtonControl button)
        {
            if (button == mouse.leftButton) return MouseButton.Left;
            if (button == mouse.rightButton) return MouseButton.Right;
            if (button == mouse.middleButton) return MouseButton.Middle;
            if (button == mouse.forwardButton) return MouseButton.Forward;
            if (button == mouse.backButton) return MouseButton.Back;
            return null;
        }
        #endregion
    }
}
