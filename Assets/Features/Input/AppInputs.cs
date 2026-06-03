using TruOS.Features.Features.Utilities.R3;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TruOS.Features.Input
{
    [DefaultExecutionOrder(-99)]
    public class AppInputs : MonoBehaviourR3
    {
        [SerializeField] private InputActionAsset _asset;

        private static AppInputs _instance;

        public static readonly AppInput Pan = new("Pan", new MouseChord(MouseButton.Middle));
        public static readonly AppInput Orbit = new("Orbit", new MouseChord(MouseButton.Middle, alt: true));
        public static readonly AppInput ContextMenu = new("Context Menu", new MouseChord(MouseButton.Right));

        public static readonly AppInput ZoomIn = new("Zoom In", new ScrollTrigger(ScrollDirection.Up));
        public static readonly AppInput ZoomOut = new("Zoom Out", new ScrollTrigger(ScrollDirection.Down));

        // --- Action-backed (resolved from InputActionAsset) ---
        public static AppInput Submit { get; private set; }
        public static AppInput Cancel { get; private set; }
        public static AppInput Delete { get; private set; }
        public static AppInput Rename { get; private set; }
        public static AppInput Undo { get; private set; }
        public static AppInput Redo { get; private set; }
        public static AppInput Duplicate { get; private set; }
        public static AppInput SelectAll { get; private set; }
        public static AppInput Copy { get; private set; }
        public static AppInput Paste { get; private set; }
        public static AppInput TogglePlayback { get; private set; }
        public static AppInput FocusSearch { get; private set; }

        protected override void Initialize()
        {
            if (_instance && _instance != this)
            {
                Destroy(this);
                return;
            }

            _instance = this;

            Submit = FromAsset("Submit", "Submit");
            Cancel = FromAsset("Cancel", "Cancel");
            Delete = FromAsset("Delete", "Delete");
            Rename = FromAsset("Rename", "Rename");
            Undo = FromAsset("Undo", "Undo");
            Redo = FromAsset("Redo", "Redo");
            Duplicate = FromAsset("Duplicate", "Duplicate");
            SelectAll = FromAsset("SelectAll", "Select All");
            Copy = FromAsset("Copy", "Copy");
            Paste = FromAsset("Paste", "Paste");
            TogglePlayback = FromAsset("TogglePlayback", "Toggle Playback");
            FocusSearch = FromAsset("FocusSearch", "Focus Search");

            RegisterGlobalActions();
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (_instance == this)
                _instance = null;
        }

        private AppInput FromAsset(string actionName, string label)
        {
            var action = _asset != null ? _asset.FindAction(actionName) : null;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (action == null)
                Debug.LogError($"[AppInputs] Action '{actionName}' not found in InputActionAsset.");
#endif

            return new AppInput(label, new ActionTrigger(action));
        }

        private void RegisterGlobalActions()
        {
            var manager = InputManager.Instance;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (!manager)
            {
                Debug.LogError("[AppInputs] InputManager not found. Action-backed inputs will not be routed.");
                return;
            }
#else
            if (!manager) return;
#endif

            manager.RegisterGlobalAction(Submit);
            manager.RegisterGlobalAction(Cancel);
            manager.RegisterGlobalAction(Delete);
            manager.RegisterGlobalAction(Rename);
            manager.RegisterGlobalAction(Undo);
            manager.RegisterGlobalAction(Redo);
            manager.RegisterGlobalAction(Duplicate);
            manager.RegisterGlobalAction(SelectAll);
            manager.RegisterGlobalAction(Copy);
            manager.RegisterGlobalAction(Paste);
            manager.RegisterGlobalAction(TogglePlayback);
            manager.RegisterGlobalAction(FocusSearch);
        }
    }
}
