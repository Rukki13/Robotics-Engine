using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Reusable widget showing program execution status with playback controls. Robot-agnostic.
/// </summary>
public class WC_ProgramStatus : MonoBehaviour
{
    #region Nested Types

    /// <summary>
    /// Robot-agnostic program display state.
    /// </summary>
    public enum ProgramDisplayState
    {
        /// <summary>No program running.</summary>
        Stopped,
        /// <summary>Program executing.</summary>
        Running,
        /// <summary>Program paused, can be resumed.</summary>
        Paused
    }

    #endregion

    #region Serialized Fields

    [Header("Status Display")]
    [SerializeField] private Image _statusIcon;
    [SerializeField] private TMP_Text _programNameLabel;
    [SerializeField] private TMP_Text _stateLabel;

    [Header("Status Icons")]
    [SerializeField] private Sprite _iconStopped;
    [SerializeField] private Sprite _iconRunning;
    [SerializeField] private Sprite _iconPaused;

    [Header("Status Colors")]
    [SerializeField] private Color _colorStopped = Color.gray;
    [SerializeField] private Color _colorRunning = new Color(0.2f, 0.8f, 0.3f);
    [SerializeField] private Color _colorPaused = new Color(1f, 0.8f, 0.2f);

    [Header("Control Buttons")]
    [SerializeField] private Button _playButton;
    [SerializeField] private Button _pauseButton;
    [SerializeField] private Button _stopButton;

    [Header("Supported/Unsupported")]
    [SerializeField] private GameObject _contentRoot;
    [SerializeField] private GameObject _unsupportedRoot;
    [SerializeField] private TMP_Text _unsupportedLabel;

    #endregion

    #region Private Fields

    private ProgramDisplayState _currentState = ProgramDisplayState.Stopped;

    #endregion

    #region Events

    /// <summary>Fired when the user presses Play.</summary>
    public event Action OnPlayRequested;

    /// <summary>Fired when the user presses Pause.</summary>
    public event Action OnPauseRequested;

    /// <summary>Fired when the user presses Stop.</summary>
    public event Action OnStopRequested;

    #endregion

    #region Unity Lifecycle

    private void Awake()
    {
        if (_playButton != null) _playButton.onClick.AddListener(() => OnPlayRequested?.Invoke());
        if (_pauseButton != null) _pauseButton.onClick.AddListener(() => OnPauseRequested?.Invoke());
        if (_stopButton != null) _stopButton.onClick.AddListener(() => OnStopRequested?.Invoke());

        UpdateDisplay();
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// Update the displayed program state.
    /// </summary>
    public void SetState(ProgramDisplayState state)
    {
        _currentState = state;
        UpdateDisplay();
    }

    /// <summary>
    /// Set the displayed program name.
    /// </summary>
    public void SetProgramName(string name)
    {
        if (_programNameLabel != null)
            _programNameLabel.text = string.IsNullOrEmpty(name) ? "No program" : name;
    }

    /// <summary>
    /// Enable or disable all control buttons.
    /// </summary>
    public void SetInteractable(bool interactable)
    {
        if (!interactable)
        {
            if (_playButton != null) _playButton.interactable = false;
            if (_pauseButton != null) _pauseButton.interactable = false;
            if (_stopButton != null) _stopButton.interactable = false;
            return;
        }

        UpdateButtonStates();
    }

    /// <summary>
    /// Mark this widget as supported or unsupported.
    /// </summary>
    public void SetSupported(bool supported, string reason = "Not supported")
    {
        if (_contentRoot != null) _contentRoot.SetActive(supported);
        if (_unsupportedRoot != null) _unsupportedRoot.SetActive(!supported);
        if (_unsupportedLabel != null) _unsupportedLabel.text = reason;
    }

    #endregion

    #region Private Methods

    private void UpdateDisplay()
    {
        Sprite icon;
        Color color;
        string stateText;

        switch (_currentState)
        {
            case ProgramDisplayState.Running:
                icon = _iconRunning;
                color = _colorRunning;
                stateText = "Running";
                break;
            case ProgramDisplayState.Paused:
                icon = _iconPaused;
                color = _colorPaused;
                stateText = "Paused";
                break;
            default:
                icon = _iconStopped;
                color = _colorStopped;
                stateText = "Stopped";
                break;
        }

        if (_statusIcon != null)
        {
            _statusIcon.sprite = icon;
            _statusIcon.color = color;
        }

        if (_stateLabel != null)
            _stateLabel.text = stateText;

        UpdateButtonStates();
    }

    private void UpdateButtonStates()
    {
        switch (_currentState)
        {
            case ProgramDisplayState.Stopped:
                if (_playButton != null) _playButton.interactable = true;
                if (_pauseButton != null) _pauseButton.interactable = false;
                if (_stopButton != null) _stopButton.interactable = false;
                break;
            case ProgramDisplayState.Running:
                if (_playButton != null) _playButton.interactable = false;
                if (_pauseButton != null) _pauseButton.interactable = true;
                if (_stopButton != null) _stopButton.interactable = true;
                break;
            case ProgramDisplayState.Paused:
                if (_playButton != null) _playButton.interactable = true;
                if (_pauseButton != null) _pauseButton.interactable = false;
                if (_stopButton != null) _stopButton.interactable = true;
                break;
        }
    }

    #endregion
}
