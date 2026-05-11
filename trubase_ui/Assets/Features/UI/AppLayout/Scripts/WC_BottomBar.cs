using TMPro;
using TruOS.Shared.Features.AppData;
using TruOS.Shared.Features.Utilities.R3;
using TruOS.Features.UI.Utilities.Buttons.PlayButton;
using UnityEngine;
using TruOS.Features.UI.Utilities.Icons.Mouse;
using TruOS.Features.Input;

namespace TruOS.Features.AppLayout
{
    public class WC_BottomBar : MonoBehaviourR3
    {
        [SerializeField] private TMP_Text _labelText;
        [SerializeField] private WC_MouseIcon _mouseItemPrefab;
        [SerializeField] private Transform _keyItemPrefab;

        #region Unity Lifecycle
        protected override void Initialize()
        {
            InputManager.Instance.OnInputUpdate += OnInputUpdate;
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
        }
        #endregion

        #region Private Methods
        private void OnInputUpdate()
        {
            
        }
        #endregion
    }
}