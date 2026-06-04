using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TruOS.Features.TruPointClouds.Calibration.GripperOffset;

namespace TruOS.Features.UI.Calibration.GripperOffset
{
    /// <summary>One row in the touch list: the TCP pose recorded for a touch + its post-solve error.</summary>
    public class WC_Calibration_GripperOffsetItem : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Labels")]
        [SerializeField] private TMP_Text _indexLabel;
        [SerializeField] private TMP_Text _poseLabel;
        [SerializeField] private TMP_Text _errorLabel;

        [Header("Error Highlight")]
        [SerializeField] private Image _errorMarker;
        [SerializeField] private float _errorWarnMm = 3f;
        [SerializeField] private Color _okColor = new(0.4f, 0.8f, 0.4f);
        [SerializeField] private Color _warnColor = new(1f, 0.5f, 0.3f);

        [Header("Controls")]
        [SerializeField] private Button _removeButton;

        #endregion

        #region Private Fields

        private Action<int> _onRemove;

        #endregion

        #region Public API

        /// <summary>Id of the touch this row represents.</summary>
        public int Id { get; private set; }

        /// <summary>Populate the row. <paramref name="onRemove"/> is re-assigned each call (WC_Lister pools rows).</summary>
        public void Setup(GripperTouch t, Action<int> onRemove)
        {
            Id = t.Id;
            _onRemove = onRemove;

            if (_indexLabel) _indexLabel.text = $"#{t.Id}";
            if (_poseLabel)
                _poseLabel.text =
                    $"pos {t.ArmPositionM.x * 1000f:0}, {t.ArmPositionM.y * 1000f:0}, {t.ArmPositionM.z * 1000f:0} mm   " +
                    $"rpy {t.ArmEulerDeg.x:0.0}, {t.ArmEulerDeg.y:0.0}, {t.ArmEulerDeg.z:0.0}°";

            bool has = t.ErrorMm >= 0f;
            if (_errorLabel) _errorLabel.text = has ? $"err {t.ErrorMm:0.0} mm" : "err —";
            if (_errorMarker)
                _errorMarker.color = !has ? Color.gray : (t.ErrorMm > _errorWarnMm ? _warnColor : _okColor);
        }

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            if (_removeButton != null)
                _removeButton.onClick.AddListener(() => _onRemove?.Invoke(Id));
        }

        #endregion
    }
}
