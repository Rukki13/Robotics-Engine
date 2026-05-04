using TruOS.Shared.Features.Utilities.R3;

namespace TruOS.TrubaseUI.Features.Input
{
    public class InputManager : MonoBehaviourR3
    {
        private static InputManager _instance;
        public static InputManager Instance
        {
            get
            {
                if (!_instance)
                    _instance = FindFirstObjectByType<InputManager>();
                return _instance;
            }
        }

        private IInputListener _currentListener;

        protected override void Initialize()
        {
            if (_instance)
            {
                Destroy(this);
                return;
            }

            _instance = this;
        }

        #region Unity Lifecycle
        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (_instance == this)
                _instance = null;
        }
        #endregion

        #region Public Methods
        public void SetInputListener(IInputListener listener)
        {
            _currentListener = listener;
        }
        #endregion
    }
}