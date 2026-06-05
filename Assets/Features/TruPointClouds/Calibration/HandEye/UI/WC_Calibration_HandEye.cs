using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TruOS.Utilities.UI.Listing;
using TruOS.Features.TruPointClouds.Calibration.HandEye;

namespace TruOS.Features.UI.Calibration.HandEye
{
    /// <summary>
    /// Widget controller for Phase A of the eye-in-hand calibration. Drives a
    /// <see cref="HandEyePhaseACalibrator"/>: wires the Start/Capture/Clear/Save
    /// buttons, renders the live quality score + metrics, and maintains the list of
    /// captured samples. Pure view layer — all logic lives in the calibrator.
    /// </summary>
    public class WC_Calibration_HandEye : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Logic")]
        [SerializeField] private HandEyePhaseACalibrator _calibrator;

        [Header("Action Buttons")]
        [SerializeField] private Button _startButton;
        [SerializeField] private Button _captureButton;
        [SerializeField] private Button _clearButton;
        [SerializeField] private Button _saveButton;

        [Header("Verify")]
        [SerializeField] private Button _loadButton;     // load most recent saved calibration
        [SerializeField] private Button _locateButton;
        [SerializeField] private TMP_Text _verifyLabel;

        [Header("Status Labels")]
        [SerializeField] private TMP_Text _stateLabel;
        [SerializeField] private TMP_Text _instructionLabel;
        [SerializeField] private TMP_Text _countLabel;
        [SerializeField] private TMP_Text _scoreLabel;
        [SerializeField] private TMP_Text _bandLabel;
        [SerializeField] private TMP_Text _residualLabel;
        [SerializeField] private TMP_Text _coverageLabel;
        [SerializeField] private TMP_Text _stabilityLabel;

        [Header("Score Bar (optional)")]
        [SerializeField] private Image _scoreFill;            // a horizontal Filled image
        [SerializeField] private Color _poorColor = new Color(0.85f, 0.3f, 0.3f);
        [SerializeField] private Color _fairColor = new Color(0.9f, 0.7f, 0.25f);
        [SerializeField] private Color _goodColor = new Color(0.5f, 0.8f, 0.4f);
        [SerializeField] private Color _excellentColor = new Color(0.35f, 0.85f, 0.5f);

        [Header("Sample List")]
        [SerializeField] private WC_Lister<WC_Calibration_HandEyeItem> _sampleLister;
        [SerializeField] private TMP_Text _emptyLabel;

        [Header("Save")]
        [SerializeField] private string _saveFileName = "handeye_phaseA.json";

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
            if (_locateButton) _locateButton.onClick.AddListener(OnLocateClicked);
            if (_loadButton) _loadButton.onClick.AddListener(OnLoadClicked);
        }

        private void OnEnable()
        {
            if (_calibrator == null) _calibrator = FindFirstObjectByType<HandEyePhaseACalibrator>();
            Subscribe();
            RenderState(_calibrator ? _calibrator.State : CalibrationState.Idle);
            RenderStatus(_calibrator ? _calibrator.CurrentStatus : null);
        }

        private void OnDisable() => Unsubscribe();

        #endregion

        #region Event Subscription

        private void Subscribe()
        {
            if (_subscribed || _calibrator == null) return;
            _calibrator.StateChanged += HandleStateChanged;
            _calibrator.CaptureStarted += HandleCaptureStarted;
            _calibrator.SampleAdded += HandleSampleAdded;
            _calibrator.SampleRejected += HandleSampleRejected;
            _calibrator.CalibrationUpdated += HandleCalibrationUpdated;
            _calibrator.ErrorOccurred += HandleError;
            _calibrator.MarkerLocated += HandleMarkerLocated;
            _subscribed = true;
        }

        private void Unsubscribe()
        {
            if (!_subscribed || _calibrator == null) return;
            _calibrator.StateChanged -= HandleStateChanged;
            _calibrator.CaptureStarted -= HandleCaptureStarted;
            _calibrator.SampleAdded -= HandleSampleAdded;
            _calibrator.SampleRejected -= HandleSampleRejected;
            _calibrator.CalibrationUpdated -= HandleCalibrationUpdated;
            _calibrator.ErrorOccurred -= HandleError;
            _calibrator.MarkerLocated -= HandleMarkerLocated;
            _subscribed = false;
        }

        #endregion

        #region Button Handlers

        private void OnStartClicked() => _calibrator?.StartSession();
        private void OnCaptureClicked() => _calibrator?.Capture();
        private void OnClearClicked() => _calibrator?.ClearSamples();
        private void OnLocateClicked() => _calibrator?.LocateMarker();

        private void OnLoadClicked()
        {
            if (_calibrator != null && _calibrator.LoadLatestResult())
                SetInstruction("Loaded saved calibration — place the marker and press Locate.");
        }

        private void OnSaveClicked()
        {
            if (_calibrator == null) return;
            string path = Path.Combine(Application.persistentDataPath, _saveFileName);
            if (_calibrator.SaveResult(path))
                SetInstruction($"Saved calibration to {path}");
        }

        #endregion

        #region Calibrator Event Handlers

        private void HandleStateChanged(CalibrationState state)
        {
            RenderState(state);
            RefreshButtons();
        }

        private void HandleCaptureStarted()
        {
            SetInstruction("Capturing… taking several readings, keep the arm still.");
            RefreshButtons();
        }

        private void HandleSampleAdded(HandEyeSample sample)
        {
            // The list + metrics are rebuilt from the status in HandleCalibrationUpdated.
            SetInstruction($"Captured pose #{sample.Id}.");
        }

        private void HandleSampleRejected(string reason)
        {
            SetInstruction($"Capture discarded: {reason}");
            RefreshButtons();
        }

        private void HandleCalibrationUpdated(CalibrationStatus status)
        {
            RenderStatus(status);
            RefreshButtons();
        }

        private void HandleError(string message) => SetInstruction($"Error: {message}");

        private void HandleMarkerLocated(MarkerLocation ml)
        {
            if (_verifyLabel == null) return;
            _verifyLabel.text = ml.DetectorOk
                ? $"Jog TCP to: {ml.TargetPositionBaseMm.x:0.0}, {ml.TargetPositionBaseMm.y:0.0}, {ml.TargetPositionBaseMm.z:0.0} mm\n" +
                  $"Marker axis (base): {ml.MarkerDirectionBase.x:0.00}, {ml.MarkerDirectionBase.y:0.00}, {ml.MarkerDirectionBase.z:0.00}  (≈ vertical if good)\n" +
                  $"detector rms {ml.DetectorRms * 1000f:0.0} mm, face {ml.FacePoints}"
                : $"Locate failed: {ml.DetectReason}";
        }

        #endregion

        #region Rendering

        private void RenderState(CalibrationState state)
        {
            if (_stateLabel) _stateLabel.text = state.ToString();
        }

        private void RenderStatus(CalibrationStatus status)
        {
            int count = status?.SampleCount ?? 0;
            int recommended = status?.RecommendedCaptures ?? 0;
            if (_countLabel) _countLabel.text = $"{count}/{recommended}";

            HandEyeResult r = status?.Result;
            if (r != null && r.Ok)
            {
                if (_scoreLabel) _scoreLabel.text = $"{r.Score:0.0}";
                if (_bandLabel)
                {
                    _bandLabel.text = r.Band.ToString();
                    _bandLabel.color = BandColor(r.Band);
                }
                if (_scoreFill)
                {
                    _scoreFill.fillAmount = Mathf.Clamp01(r.Score / 100f);
                    _scoreFill.color = BandColor(r.Band);
                }
                if (_residualLabel) _residualLabel.text = $"pos {r.PosRmsMm:0.0} mm | dir {r.DirRmsDeg:0.00}°";
                if (_coverageLabel) _coverageLabel.text = $"{r.Coverage * 100f:0}%";
                if (_stabilityLabel)
                    _stabilityLabel.text = r.HasStability
                        ? $"±{r.LooRotationDeg:0.00}° / ±{r.LooTranslationMm:0.0} mm"
                        : "—";
            }
            else
            {
                if (_scoreLabel) _scoreLabel.text = "—";
                if (_bandLabel) { _bandLabel.text = "—"; _bandLabel.color = Color.gray; }
                if (_scoreFill) { _scoreFill.fillAmount = 0f; _scoreFill.color = _poorColor; }
                if (_residualLabel) _residualLabel.text = "pos — | dir —";
                if (_coverageLabel) _coverageLabel.text = "—";
                if (_stabilityLabel) _stabilityLabel.text = "—";
            }

            RebuildSampleList(status);
            UpdateInstruction(status);
        }

        private void RebuildSampleList(CalibrationStatus status)
        {
            IReadOnlyList<HandEyeSample> samples = status?.Samples;
            int count = samples?.Count ?? 0;

            // WC_Lister pools rows: Set reuses/instantiates as needed and hides extras.
            _sampleLister.Set(count, (item, i) => item.Setup(samples[i], OnSampleRemoveRequested));

            if (_emptyLabel)
                _emptyLabel.gameObject.SetActive(count == 0);
        }

        private void OnSampleRemoveRequested(int sampleId) => _calibrator?.RemoveSample(sampleId);

        private void UpdateInstruction(CalibrationStatus status)
        {
            CalibrationState state = _calibrator ? _calibrator.State : CalibrationState.Idle;
            int count = status?.SampleCount ?? 0;
            int recommended = status?.RecommendedCaptures ?? 0;

            switch (state)
            {
                case CalibrationState.Idle:
                    SetInstruction("Press Start to begin the calibration.");
                    break;
                case CalibrationState.Capturing:
                    // instruction already set by HandleCaptureStarted
                    break;
                case CalibrationState.Ready:
                    SetInstruction($"Quality is good ({status?.Result?.Score:0.0}). Capture more to refine, or Save.");
                    break;
                default: // Collecting
                    if (count < 3)
                        SetInstruction($"Move the marker, jog to view it, then Capture. {count}/{recommended} (need ≥3 to solve).");
                    else
                        SetInstruction($"Keep capturing well-spread, rotated views. {count}/{recommended}.");
                    break;
            }
        }

        private void RefreshButtons()
        {
            CalibrationState state = _calibrator ? _calibrator.State : CalibrationState.Idle;
            int count = _calibrator?.CurrentStatus?.SampleCount ?? 0;
            bool hasResult = _calibrator?.CurrentStatus?.Result?.Ok ?? false;
            bool busy = state == CalibrationState.Capturing;

            if (_startButton) _startButton.interactable = !busy;
            if (_captureButton)
                _captureButton.interactable = !busy &&
                    (state == CalibrationState.Collecting || state == CalibrationState.Ready);
            if (_clearButton) _clearButton.interactable = !busy && count > 0;
            if (_saveButton) _saveButton.interactable = !busy && hasResult;
            if (_locateButton) _locateButton.interactable = !busy && hasResult;
            if (_loadButton) _loadButton.interactable = !busy;   // available without a session
        }

        private void SetInstruction(string text)
        {
            if (_instructionLabel) _instructionLabel.text = text;
        }

        private Color BandColor(QualityBand band) => band switch
        {
            QualityBand.Excellent => _excellentColor,
            QualityBand.Good => _goodColor,
            QualityBand.Fair => _fairColor,
            QualityBand.Poor => _poorColor,
            _ => Color.gray,
        };

        #endregion
    }
}
