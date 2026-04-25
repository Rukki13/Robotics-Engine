using TMPro;
using TruOS.TrubaseUI.Features.UI.Sliders;
using UnityEngine;
using UnityEngine.Events;

namespace TruOS.TrubaseUI.Features.UI.Speed
{
    public class WC_SpeedSlider : MonoBehaviour
    {
        [SerializeField] private WC_Slider _slider;
        [SerializeField] private TMP_Text _valueText;
        public int ValueTextDecimals = 2;

        #region Public Properties
        public WC_Slider WC_Slider => _slider;
        #endregion

        #region Unity Lifecycle
        void Awake()
        {
            _slider.OnValueChanged += UI_OnValueChanged;
        }
        #endregion

        #region Private Methods
        private void UI_OnValueChanged(float value)
        {
            _valueText.text = value.ToString($"F{ValueTextDecimals}");
        }
        #endregion
    }
}