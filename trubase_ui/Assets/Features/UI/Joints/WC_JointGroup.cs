using System;
using System.Collections;
using System.Collections.Generic;
using TruOS.Shared.Utilities.Logging;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

namespace TruOS.TrubaseUI.Features.UI.Joints
{
    public class WC_JointGroup : MonoBehaviour
    {
        #region Serialized Fields
        [Header("Joint Group")]
        [SerializeField]
        private WC_JointSlider _jointSliderPrefab;
        private readonly List<WC_JointSlider> _jointSliders = new();

        [Header("Supported/Unsupported")]
        [SerializeField]
        private RectTransform _contentRT;

        [SerializeField]
        private GameObject _unsupportedRoot;

        [SerializeField]
        private TMP_Text _unsupportedLabel;
        private Coroutine _updateDimensionsCoroutine;
        #endregion

        private bool _mustUpdateDimensions;

        #region Public Properties
        public int JointCount => _jointSliders.Count;
        #endregion

        #region Events
        public event Action<int, float> OnJointValueChanged;
        #endregion

        #region Unity Lifecycle
        void OnEnable()
        {
            if (_mustUpdateDimensions)
            {
                if (_updateDimensionsCoroutine != null)
                    StopCoroutine(_updateDimensionsCoroutine);
                _updateDimensionsCoroutine = StartCoroutine(UpdateDimensionsAsync());
            }
        }
        #endregion

        #region Public Methods
        public WC_JointSlider GetJointSlider(int index)
        {
            if (index < 0 || index >= _jointSliders.Count)
            {
                MyLogger<WC_JointGroup>.StaticLogError(
                    $"Index {index} is out of range for joint sliders."
                );
                return null;
            }
            return _jointSliders[index];
        }

        public int AddJointSlider(string jointName, float initialValue)
        {
            WC_JointSlider slider = Instantiate(_jointSliderPrefab, _contentRT);
            slider.name = jointName;
            _jointSliders.Add(slider);

            slider.Initialize(jointName, initialValue);
            if (!gameObject.activeInHierarchy)
                _mustUpdateDimensions = true;
            else
            {
                if (_updateDimensionsCoroutine != null)
                    StopCoroutine(_updateDimensionsCoroutine);
                _updateDimensionsCoroutine = StartCoroutine(UpdateDimensionsAsync());
            }

            return _jointSliders.Count - 1;
        }

        public void SetAllJointAngles(float value)
        {
            foreach (WC_JointSlider slider in _jointSliders)
            {
                slider.SetValue(value);
            }
        }

        public void SetSupported()
        {
            if (_contentRT)
                _contentRT.gameObject.SetActive(true);
            if (_unsupportedRoot)
                _unsupportedRoot.SetActive(false);
            if (_unsupportedLabel)
                _unsupportedLabel.text = string.Empty;
        }

        public void SetUnsupported(string reason)
        {
            if (_contentRT)
                _contentRT.gameObject.SetActive(false);
            if (_unsupportedRoot)
                _unsupportedRoot.SetActive(true);
            if (_unsupportedLabel)
                _unsupportedLabel.text = reason;
        }
        #endregion

        #region Private Methods
        public void ClearJoints()
        {
            foreach (WC_JointSlider slider in _jointSliders)
            {
                if (slider)
                    Destroy(slider.gameObject);
            }
            _jointSliders.Clear();
        }

        private IEnumerator UpdateDimensionsAsync()
        {
            yield return null;
            float totalHeight = 0f;
            foreach (WC_JointSlider slider in _jointSliders)
            {
                totalHeight += slider.GetComponent<RectTransform>().sizeDelta.y;
            }
            RectTransform rectTransform = GetComponent<RectTransform>();
            rectTransform.sizeDelta = new Vector2(rectTransform.sizeDelta.x, totalHeight);
            _updateDimensionsCoroutine = null;
        }
        #endregion
    }
}
