using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TruOS.Utilities.UI.Listing;
using TruOS.Features.TruPointClouds.Calibration.GripperOffset;

namespace TruOS.Features.UI.Calibration.GripperOffset
{
    /// <summary>
    /// Widget controller for Phase B (gripper-offset teach). Drives a
    /// <see cref="GripperOffsetCalibrator"/>: wires Start/Capture/Clear/Save, renders the solved
    /// offset + residual + orientation spread, and lists the recorded touches. Pure view layer.
    /// </summary>
    public class WC_Calibration_GripperOffset : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Logic")]
        [SerializeField] private GripperOffsetCalibrator _calibrator;

        [Header("Action Buttons")]
        [SerializeField] private Button _startButton;
        [SerializeField] private Button _captureButton;
        [SerializeField] private Button _clearButton;
        [SerializeField] private Button _saveButton;

        [Header("Status Labels")]
        [SerializeField] private TMP_Text _stateLabel;
        [SerializeField] private TMP_Text _instructionLabel;
        [SerializeField] private TMP_Text _countLabel;
        [SerializeField] private TMP_Text _offsetLabel;
        [SerializeField] private TMP_Text _residualLabel;
        [SerializeField] private TMP_Text _coverageLabel;

        [Header("Look axis")]
        [SerializeField] private TMP_Text _axisLabel;

        [Header("Touch List")]
        [SerializeField] private WC_Lister<WC_Calibration_GripperOffsetItem> _touchLister;
        [SerializeField] private TMP_Text _emptyLabel;

        [Header("Save")]
        [SerializeField] private string _saveFileName = "gripper_offset.json";

        #endregion

        #region Private Fields

        private bool _subscribed;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            if (_startButton) _startButton.onClick.AddListener(OnStartClicked);
            if (_captureButton) _captureButton.onClick.AddListener(OnCaptureClicked);
            if (_clearButton) _clearButton.onClick.AddListener(OnClearClicked);
            if (_saveButton) _saveButton.onClick.AddListener(OnSaveClicked);
        }

        private void OnEnable()
        {
            if (_calibrator == null) _calibrator = FindFirstObjectByType<GripperOffsetCalibrator>();
            Subscribe();
            RefreshAll();
        }

        private void OnDisable() => Unsubscribe();

        #endregion

        #region Event Subscription

        private void Subscribe()
        {
            if (_subscribed || _calibrator == null) return;
            _calibrator.StateChanged += OnStateChanged;
            _calibrator.TouchAdded += OnTouchAdded;
            _calibrator.TouchRemoved += OnTouchRemoved;
            _calibrator.Solved += OnSolved;
            _calibrator.ErrorOccurred += OnError;
            _subscribed = true;
        }

        private void Unsubscribe()
        {
            if (!_subscribed || _calibrator == null) return;
            _calibrator.StateChanged -= OnStateChanged;
            _calibrator.TouchAdded -= OnTouchAdded;
            _calibrator.TouchRemoved -= OnTouchRemoved;
            _calibrator.Solved -= OnSolved;
            _calibrator.ErrorOccurred -= OnError;
            _subscribed = false;
        }

        #endregion

        #region Button Handlers

        private void OnStartClicked() => _calibrator?.StartSession();
        private void OnCaptureClicked() => _calibrator?.Capture();
        private void OnClearClicked() => _calibrator?.ClearTouches();

        private void OnSaveClicked()
        {
            if (_calibrator == null) return;
            string path = Path.Combine(Application.persistentDataPath, _saveFileName);
            if (_calibrator.Save(path)) SetInstruction($"Saved gripper offset to {path}");
        }

        #endregion

        #region Calibrator Event Handlers

        private void OnStateChanged(GripperOffsetState s) => RefreshAll();
        private void OnTouchAdded(GripperTouch t) => RefreshAll();
        private void OnTouchRemoved(int id) => RefreshAll();
        private void OnSolved(GripperOffsetResult r) => RefreshAll();
        private void OnError(string msg) => SetInstruction($"Error: {msg}");

        #endregion

        #region Rendering

        private void RefreshAll()
        {
            GripperOffsetState state = _calibrator ? _calibrator.State : GripperOffsetState.Idle;
            GripperOffsetResult r = _calibrator != null ? _calibrator.CurrentResult : null;
            IReadOnlyList<GripperTouch> touches = _calibrator != null ? _calibrator.Touches : null;
            int count = touches?.Count ?? 0;

            if (_stateLabel) _stateLabel.text = state.ToString();
            if (_countLabel) _countLabel.text = count.ToString();

            if (r is { Ok: true })
            {
                if (_offsetLabel) _offsetLabel.text = $"g ({r.OffsetM.x * 1000f:0.0}, {r.OffsetM.y * 1000f:0.0}, {r.OffsetM.z * 1000f:0.0}) mm";
                if (_residualLabel) _residualLabel.text = $"residual {r.ResidualMm:0.0} mm (max {r.MaxErrorMm:0.0})";
                if (_coverageLabel) _coverageLabel.text = $"orientation spread {r.CoverageDeg:0}°";
            }
            else
            {
                if (_offsetLabel) _offsetLabel.text = "g —";
                if (_residualLabel) _residualLabel.text = "residual —";
                if (_coverageLabel) _coverageLabel.text = "orientation spread —";
            }

            if (_axisLabel)
            {
                string look = r is { HasLookAxis: true }
                    ? $"look ({r.LookAxisFlange.x:0.00}, {r.LookAxisFlange.y:0.00}, {r.LookAxisFlange.z:0.00})"
                    : "look —";
                string right = r is { HasRightAxis: true }
                    ? $"right ({r.RightAxisFlange.x:0.00}, {r.RightAxisFlange.y:0.00}, {r.RightAxisFlange.z:0.00})"
                    : "right —";
                _axisLabel.text = $"{look}   {right}";
            }

            if (touches != null)
                _touchLister.Set(count, (item, i) => item.Setup(touches[i], OnRemoveRequested));
            if (_emptyLabel) _emptyLabel.gameObject.SetActive(count == 0);

            UpdateInstruction(state, r, count);
            RefreshButtons(state, r, count);
        }

        private void OnRemoveRequested(int id) => _calibrator?.RemoveTouch(id);

        private void UpdateInstruction(GripperOffsetState state, GripperOffsetResult r, int count)
        {
            if (state == GripperOffsetState.Idle) { SetInstruction("Press Start to begin the gripper-offset teach."); return; }

            GripperTeachStep step = _calibrator != null ? _calibrator.Step : GripperTeachStep.Touch;
            switch (step)
            {
                case GripperTeachStep.Touch:
                    SetInstruction(count < 4
                        ? $"Touch the tip with the gripper point from a new wrist angle. ({count}/4 min)"
                        : $"Keep touching from varied wrist angles until the offset is confident (spread {r?.CoverageDeg:0}°). ({count} touches)");
                    break;
                case GripperTeachStep.TubeEndA:
                    SetInstruction("Offset solved ✓. Touch ONE END of the thin tube with the gripper point, then Capture.");
                    break;
                case GripperTeachStep.TubeEndB:
                    SetInstruction("Now touch the OTHER END of the tube, then Capture.");
                    break;
                case GripperTeachStep.Aim:
                    SetInstruction("Aim the gripper's LOOK axis (approach, into the fold) parallel to the tube, then Capture.");
                    break;
                case GripperTeachStep.AimRight:
                    SetInstruction("Aim the gripper's RIGHT axis (jaw opening) parallel to the same tube, then Capture.");
                    break;
                case GripperTeachStep.Done:
                    SetInstruction($"Done — offset + look + right axes solved (residual {r?.ResidualMm:0.0} mm). Save it.");
                    break;
            }
        }

        private void RefreshButtons(GripperOffsetState state, GripperOffsetResult r, int count)
        {
            bool hasResult = r is { Ok: true };
            GripperTeachStep step = _calibrator != null ? _calibrator.Step : GripperTeachStep.Touch;
            if (_startButton) _startButton.interactable = true;
            if (_captureButton) _captureButton.interactable = state != GripperOffsetState.Idle && step != GripperTeachStep.Done;
            if (_clearButton) _clearButton.interactable = count > 0;
            if (_saveButton) _saveButton.interactable = hasResult;
        }

        private void SetInstruction(string text)
        {
            if (_instructionLabel) _instructionLabel.text = text;
        }

        #endregion
    }
}
