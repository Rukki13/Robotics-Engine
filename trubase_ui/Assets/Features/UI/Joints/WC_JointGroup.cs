using System;
using System.Collections.Generic;
using TruOS.Shared.Utilities.Logging;
using TMPro;
using UnityEngine;
using TruOS.TrubaseUI.Features.UI.FloatingPanels;
using UnityEngine.UI;

namespace TruOS.TrubaseUI.Features.UI.Joints
{
    public class WC_JointGroup : MonoBehaviour
    {
        #region Serialized Fields
        [Header("Joint Group")]
        [SerializeField] private WC_JointSlider _jointSliderPrefab;
        [SerializeField] private RectTransform _jointSliderParentRT;
        [SerializeField] private Button _button;
        [SerializeField] private TMP_Text _buttonLabel;
        #endregion

        private readonly List<WC_JointSlider> _jointSliders = new();

        #region Public Properties
        public int JointCount => _jointSliders.Count;
        #endregion

        #region Events
        public event Action OnApplyRequested;
        #endregion

        #region Unity Lifecycle
        private void Awake()
        {
            if (_button)
                _button.onClick.AddListener(UI_ButtonClicked);
        }

        void OnDestroy()
        {
            if (_button)
                _button.onClick.RemoveListener(UI_ButtonClicked);
        }
        #endregion

        #region Public Methods
        public WC_JointSlider GetJointSlider(int index)
        {
            if (index < 0 || index >= _jointSliders.Count)
            {
                MyLogger<WC_JointGroup>.StaticLogError($"Index {index} is out of range for joint sliders.");
                return null;
            }
            return _jointSliders[index];
        }

        public int AddJointSlider(string jointName, float initialValue, float minValue, float maxValue)
        {
            WC_JointSlider slider = Instantiate(_jointSliderPrefab, _jointSliderParentRT);
            int index = _jointSliders.Count;
            _jointSliders.Add(slider);
            slider.Initialize(jointName, initialValue, minValue, maxValue);

            if (!slider.TryGetComponent(out ContentSizeListener contentSizeListener))
                contentSizeListener = slider.gameObject.AddComponent<ContentSizeListener>();

            return index;
        }

        public void SetActionButtonLabel(string text)
        {
            if (_buttonLabel) _buttonLabel.text = text;
        }

        public void LockAll()
        {
            foreach (var slider in _jointSliders)
                slider.Lock();
        }

        public void UnlockAll()
        {
            foreach (var slider in _jointSliders)
                slider.Unlock();
        }

        public void SetAllJointAngles(float value)
        {
            foreach (WC_JointSlider slider in _jointSliders)
                slider.SetValue(value);
        }

        public void ClearJoints()
        {
            foreach (WC_JointSlider slider in _jointSliders)
            {
                if (slider)
                    Destroy(slider.gameObject);
            }
            _jointSliders.Clear();
        }
        #endregion

        #region Private Methods
        private void UI_ButtonClicked()
        {
            OnApplyRequested?.Invoke();
        }
        #endregion
    }
}
