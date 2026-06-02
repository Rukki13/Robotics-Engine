using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TruOS.Features.Input
{
    [Flags]
    public enum ModifierKeys
    {
        None  = 0,
        Ctrl  = 1 << 0,
        Alt   = 1 << 1,
        Shift = 1 << 2
    }

    public enum MouseButton { Left, Right, Middle, Forward, Back }

    public enum ScrollDirection { Any, Up, Down, Left, Right }

    public abstract class InputTrigger
    {
        public abstract string GetDisplayString();
    }

    public sealed class KeyChord : InputTrigger
    {
        public readonly Key  Key;
        public readonly bool Ctrl;
        public readonly bool Alt;
        public readonly bool Shift;

        private readonly ModifierKeys _requiredModifiers;

        public KeyChord(Key key, bool ctrl = false, bool alt = false, bool shift = false)
        {
            Key   = key;
            Ctrl  = ctrl;
            Alt   = alt;
            Shift = shift;
            _requiredModifiers =
                (ctrl  ? ModifierKeys.Ctrl  : ModifierKeys.None) |
                (alt   ? ModifierKeys.Alt   : ModifierKeys.None) |
                (shift ? ModifierKeys.Shift : ModifierKeys.None);
        }

        public bool Matches(Key key, ModifierKeys modifiers)
            => key == Key && modifiers == _requiredModifiers;

        public override string GetDisplayString()
            => (Ctrl  ? "Ctrl+"  : "")
             + (Alt   ? "Alt+"   : "")
             + (Shift ? "Shift+" : "")
             + Key;
    }

    public sealed class MouseChord : InputTrigger
    {
        public readonly MouseButton Button;
        public readonly bool        Ctrl;
        public readonly bool        Alt;
        public readonly bool        Shift;

        private readonly ModifierKeys _requiredModifiers;

        public MouseChord(MouseButton button, bool ctrl = false, bool alt = false, bool shift = false)
        {
            Button = button;
            Ctrl   = ctrl;
            Alt    = alt;
            Shift  = shift;
            _requiredModifiers =
                (ctrl  ? ModifierKeys.Ctrl  : ModifierKeys.None) |
                (alt   ? ModifierKeys.Alt   : ModifierKeys.None) |
                (shift ? ModifierKeys.Shift : ModifierKeys.None);
        }

        public bool Matches(MouseButton button, ModifierKeys modifiers)
            => button == Button && modifiers == _requiredModifiers;

        public override string GetDisplayString()
        {
            string label = Button switch
            {
                MouseButton.Left    => "LMB",
                MouseButton.Right   => "RMB",
                MouseButton.Middle  => "MMB",
                MouseButton.Forward => "Mouse Fwd",
                MouseButton.Back    => "Mouse Back",
                _                   => Button.ToString()
            };
            return (Ctrl  ? "Ctrl+"  : "")
                 + (Alt   ? "Alt+"   : "")
                 + (Shift ? "Shift+" : "")
                 + label;
        }
    }

    public sealed class ScrollTrigger : InputTrigger
    {
        public readonly ScrollDirection Direction;
        public readonly bool            Ctrl;
        public readonly bool            Alt;
        public readonly bool            Shift;

        private readonly ModifierKeys _requiredModifiers;

        public ScrollTrigger(ScrollDirection direction = ScrollDirection.Any,
                             bool ctrl = false, bool alt = false, bool shift = false)
        {
            Direction = direction;
            Ctrl      = ctrl;
            Alt       = alt;
            Shift     = shift;
            _requiredModifiers =
                (ctrl  ? ModifierKeys.Ctrl  : ModifierKeys.None) |
                (alt   ? ModifierKeys.Alt   : ModifierKeys.None) |
                (shift ? ModifierKeys.Shift : ModifierKeys.None);
        }

        public bool Matches(Vector2 delta, ModifierKeys modifiers)
        {
            if (modifiers != _requiredModifiers) return false;
            return Direction switch
            {
                ScrollDirection.Any   => true,
                ScrollDirection.Up    => delta.y > 0f,
                ScrollDirection.Down  => delta.y < 0f,
                ScrollDirection.Right => delta.x > 0f,
                ScrollDirection.Left  => delta.x < 0f,
                _                     => false
            };
        }

        public override string GetDisplayString()
        {
            string label = Direction switch
            {
                ScrollDirection.Any   => "Scroll",
                ScrollDirection.Up    => "Scroll Up",
                ScrollDirection.Down  => "Scroll Down",
                ScrollDirection.Left  => "Scroll Left",
                ScrollDirection.Right => "Scroll Right",
                _                     => "Scroll"
            };
            return (Ctrl  ? "Ctrl+"  : "")
                 + (Alt   ? "Alt+"   : "")
                 + (Shift ? "Shift+" : "")
                 + label;
        }
    }

    public sealed class ActionTrigger : InputTrigger
    {
        public readonly InputAction Action;

        public ActionTrigger(InputAction action) => Action = action;

        public override string GetDisplayString()
            => Action?.GetBindingDisplayString() ?? string.Empty;
    }

    // -------------------------------------------------------------------------

    public sealed class AppInput
    {
        public readonly string       Label;
        public readonly InputTrigger Trigger;

        public AppInput(string label, InputTrigger trigger)
        {
            Label   = label;
            Trigger = trigger;
        }

        public string GetBindingDisplay() => Trigger?.GetDisplayString() ?? string.Empty;
    }
}
