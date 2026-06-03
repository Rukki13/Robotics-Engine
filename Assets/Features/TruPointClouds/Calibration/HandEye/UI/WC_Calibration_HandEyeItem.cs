using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TruOS.Features.TruPointClouds.Calibration.HandEye;

namespace TruOS.Features.UI.Calibration.HandEye
{
    /// <summary>
    /// One row in the captured-samples list: shows the arm pose and the camera's
    /// reported cylinder axis for a single capture, plus its post-solve residual,
    /// and a button to remove it.
    /// </summary>
    public class WC_Calibration_HandEyeItem : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Labels")]
        [SerializeField] private TMP_Text _indexLabel;
        [SerializeField] private TMP_Text _poseLabel;       // arm flange pose
        [SerializeField] private TMP_Text _cameraLabel;     // camera axis point + direction
        [SerializeField] private TMP_Text _residualLabel;   // fit error after solve
        [SerializeField] private TMP_Text _reasonLabel;     // detector reason

        [Header("Residual Highlight")]
        [SerializeField] private Image _residualMarker;
        [SerializeField] private float _residualWarnMm = 4f;
        [SerializeField] private Color _residualOkColor = new(0.4f, 0.8f, 0.4f);
        [SerializeField] private Color _residualWarnColor = new(1f, 0.5f, 0.3f);

        [Header("Controls")]
        [SerializeField] private Button _removeButton;

        #endregion

        #region Private Fields

        private Action<int> _onRemove;

        #endregion

        #region Public API

        /// <summary>Id of the sample this row represents.</summary>
        public int Id { get; private set; }

        /// <summary>
        /// Populate the row from a sample. <paramref name="onRemove"/> is invoked with
        /// the sample id when the remove button is pressed. Re-assigned on every call so
        /// it stays correct when WC_Lister reuses (pools) this row.
        /// </summary>
        public void Setup(HandEyeSample s, Action<int> onRemove)
        {
            Id = s.Id;
            _onRemove = onRemove;

            if (_indexLabel) _indexLabel.text = $"#{s.Id}";

            if (_poseLabel)
                _poseLabel.text =
                    $"pos {s.ArmPositionM.x * 1000f:0}, {s.ArmPositionM.y * 1000f:0}, {s.ArmPositionM.z * 1000f:0} mm   " +
                    $"rpy {s.ArmEulerDeg.x:0.0}, {s.ArmEulerDeg.y:0.0}, {s.ArmEulerDeg.z:0.0}°";

            if (_cameraLabel)
                _cameraLabel.text =
                    $"cam {s.AxisPointCam.x:0.000}, {s.AxisPointCam.y:0.000}, {s.AxisPointCam.z:0.000} m   " +
                    $"dir {s.AxisDirectionCam.x:0.00}, {s.AxisDirectionCam.y:0.00}, {s.AxisDirectionCam.z:0.00}";

            bool hasResidual = s.PosErrorMm >= 0f;
            if (_residualLabel)
                _residualLabel.text = hasResidual
                    ? $"err {s.PosErrorMm:0.0} mm / {s.DirErrorDeg:0.00}°"
                    : "err —";

            if (_residualMarker)
                _residualMarker.color = !hasResidual
                    ? Color.gray
                    : (s.PosErrorMm > _residualWarnMm ? _residualWarnColor : _residualOkColor);

            if (_reasonLabel) _reasonLabel.text = s.DetectReason ?? "";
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
