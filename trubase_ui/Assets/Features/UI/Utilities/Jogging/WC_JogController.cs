using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TruOS.TrubaseUI.Features.UI;

/// <summary>
/// Reusable widget for Cartesian JOG control (translation + rotation).
/// Fires events when the user requests a jog movement. Robot-agnostic.
/// </summary>
public class WC_JogController : MonoBehaviour
{
    #region Nested Types

    /// <summary>
    /// Robot-agnostic jog axis.
    /// </summary>
    public enum Axis
    {
        /// <summary>X translation.</summary>
        X,
        /// <summary>Y translation.</summary>
        Y,
        /// <summary>Z translation.</summary>
        Z,
        /// <summary>Rotation about X.</summary>
        RX,
        /// <summary>Rotation about Y.</summary>
        RY,
        /// <summary>Rotation about Z.</summary>
        RZ
    }

    /// <summary>
    /// Robot-agnostic coordinate reference frame.
    /// </summary>
    public enum RefFrame
    {
        /// <summary>Robot base coordinate frame.</summary>
        Base,
        /// <summary>Current tool coordinate frame.</summary>
        Tool,
        /// <summary>Active workpiece coordinate frame.</summary>
        Workpiece
    }

    /// <summary>
    /// Data payload for a jog request.
    /// </summary>
    public struct JogRequest
    {
        /// <summary>The axis to jog along.</summary>
        public Axis Axis;
        /// <summary>Direction: +1 or -1.</summary>
        public int Direction;
        /// <summary>Distance/step size from the slider.</summary>
        public float Distance;
        /// <summary>Coordinate frame for the movement.</summary>
        public RefFrame ReferenceFrame;
    }

    #endregion

    #region Serialized Fields

    [Header("Translation Buttons")]
    [SerializeField] private PointerPressEvent _btnXPlus;
    [SerializeField] private PointerPressEvent _btnXMinus;
    [SerializeField] private PointerPressEvent _btnYPlus;
    [SerializeField] private PointerPressEvent _btnYMinus;
    [SerializeField] private PointerPressEvent _btnZPlus;
    [SerializeField] private PointerPressEvent _btnZMinus;

    [Header("Rotation Buttons")]
    [SerializeField] private PointerPressEvent _btnRXPlus;
    [SerializeField] private PointerPressEvent _btnRXMinus;
    [SerializeField] private PointerPressEvent _btnRYPlus;
    [SerializeField] private PointerPressEvent _btnRYMinus;
    [SerializeField] private PointerPressEvent _btnRZPlus;
    [SerializeField] private PointerPressEvent _btnRZMinus;

    [Header("Distance Control")]
    [SerializeField] private Slider _distanceSlider;
    [SerializeField] private TMP_InputField _distanceLabel;
    [SerializeField] private float _minDistance = 1f;
    [SerializeField] private float _maxDistance = 100f;
    [SerializeField] private string _distanceUnit = "mm";

    [Header("Reference Frame Toggles")]
    [SerializeField] private Button _btnFrameBase;
    [SerializeField] private Button _btnFrameTool;
    [SerializeField] private Button _btnFrameWorkpiece;

    [Header("Frame Toggle Visuals")]
    [SerializeField] private Image _imgFrameBase;
    [SerializeField] private Image _imgFrameTool;
    [SerializeField] private Image _imgFrameWorkpiece;
    [SerializeField] private Color _activeFrameColor = Color.white;
    [SerializeField] private Color _inactiveFrameColor = Color.gray;

    [Header("Supported/Unsupported")]
    [SerializeField] private GameObject _contentRoot;
    [SerializeField] private GameObject _unsupportedRoot;
    [SerializeField] private TMP_Text _unsupportedLabel;

    #endregion

    #region Private Fields

    private RefFrame _currentFrame = RefFrame.Base;
    private PointerPressEvent[] _allButtons;
    private bool _isInitialized = false;

    #endregion

    #region Public Properties

    /// <summary>Current distance/step value from the slider.</summary>
    public float Distance => _distanceSlider != null ? _distanceSlider.value : _minDistance;

    /// <summary>Currently selected reference frame.</summary>
    public RefFrame CurrentFrame => _currentFrame;

    #endregion

    #region Events

    /// <summary>Fired when the user requests a jog movement.</summary>
    public event Action<JogRequest> OnJogRequested;

    /// <summary>Fired when the user changes the reference frame.</summary>
    public event Action<RefFrame> OnFrameChanged;

    #endregion

    #region Unity Lifecycle
    void Awake()
    {
        if (!_isInitialized)
        {
            TryInitialize();
        }
    }
    #endregion

    #region Public Methods

    /// <summary>
    /// Enable or disable all jog buttons and the slider.
    /// </summary>
    public void SetInteractable(bool interactable)
    {
        TryInitialize();
        foreach (PointerPressEvent button in _allButtons)
        {
            if (button != null) button.IsInteractable = interactable;
        }

        if (_distanceSlider != null) _distanceSlider.interactable = interactable;
        if (_btnFrameBase != null) _btnFrameBase.interactable = interactable;
        if (_btnFrameTool != null) _btnFrameTool.interactable = interactable;
        if (_btnFrameWorkpiece != null) _btnFrameWorkpiece.interactable = interactable;
    }

    /// <summary>
    /// Programmatically set the reference frame and update visuals.
    /// </summary>
    public void SetFrame(RefFrame frame)
    {
        _currentFrame = frame;
        UpdateFrameVisuals();
        OnFrameChanged?.Invoke(frame);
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
    private void TryInitialize()
    {
        if (_isInitialized)
            return;
            
        _allButtons = new[]
        {
            _btnXPlus, _btnXMinus, _btnYPlus, _btnYMinus, _btnZPlus, _btnZMinus,
            _btnRXPlus, _btnRXMinus, _btnRYPlus, _btnRYMinus, _btnRZPlus, _btnRZMinus
        };

        WireButton(_btnXPlus, Axis.X, 1);
        WireButton(_btnXMinus, Axis.X, -1);
        WireButton(_btnYPlus, Axis.Y, 1);
        WireButton(_btnYMinus, Axis.Y, -1);
        WireButton(_btnZPlus, Axis.Z, 1);
        WireButton(_btnZMinus, Axis.Z, -1);
        WireButton(_btnRXPlus, Axis.RX, 1);
        WireButton(_btnRXMinus, Axis.RX, -1);
        WireButton(_btnRYPlus, Axis.RY, 1);
        WireButton(_btnRYMinus, Axis.RY, -1);
        WireButton(_btnRZPlus, Axis.RZ, 1);
        WireButton(_btnRZMinus, Axis.RZ, -1);

        if (_btnFrameBase != null) _btnFrameBase.onClick.AddListener(() => SetFrame(RefFrame.Base));
        if (_btnFrameTool != null) _btnFrameTool.onClick.AddListener(() => SetFrame(RefFrame.Tool));
        if (_btnFrameWorkpiece != null) _btnFrameWorkpiece.onClick.AddListener(() => SetFrame(RefFrame.Workpiece));

        if (_distanceSlider != null)
        {
            _distanceSlider.minValue = _minDistance;
            _distanceSlider.maxValue = _maxDistance;
            _distanceSlider.onValueChanged.AddListener(OnDistanceChanged);
            OnDistanceChanged(_distanceSlider.value);
        }

        UpdateFrameVisuals();
        _isInitialized = true;
    }

    private void WireButton(PointerPressEvent button, Axis axis, int direction)
    {
        if (button != null)
            button.SubscribeOnPointerDown(() => RequestJog(axis, direction));
    }

    private void RequestJog(Axis axis, int direction)
    {
        OnJogRequested?.Invoke(new JogRequest
        {
            Axis = axis,
            Direction = direction,
            Distance = Distance,
            ReferenceFrame = _currentFrame
        });
    }

    private void UpdateFrameVisuals()
    {
        SetFrameHighlight(_imgFrameBase, _currentFrame == RefFrame.Base);
        SetFrameHighlight(_imgFrameTool, _currentFrame == RefFrame.Tool);
        SetFrameHighlight(_imgFrameWorkpiece, _currentFrame == RefFrame.Workpiece);
    }

    private void SetFrameHighlight(Image img, bool active)
    {
        if (img != null)
            img.color = active ? _activeFrameColor : _inactiveFrameColor;
    }

    private void OnDistanceChanged(float value)
    {
        if (_distanceLabel != null)
            _distanceLabel.text = $"{value:F1} {_distanceUnit}";
    }

    #endregion
}
