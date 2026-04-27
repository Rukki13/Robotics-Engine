using TruOS.Shared.Utilities.Logging;
using TruOS.Shared.Features.Utilities.Connections;
using TruOS.TrubaseUI.Features.UI.FloatingPanels;
using TruOS.TrubaseUI.Features.UI.Joints;
using TruOS.TrubaseUI.Features.UI.WidgetStores;
using TruOS.UI.Utilities.Messages;
using UnityEngine;

/// <summary>
/// Fairino-specific widget controller orchestrator.
/// Requests reusable sub-widgets from a WidgetProvider and wires them to the FairinoFR20Driver.
/// </summary>
public class WC_Fairino : MonoBehaviour
{
    #region Serialized Fields

    [Header("Dependencies")]
    [SerializeField] private float _driverPollInterval = 0.5f;
    private FairinoFR20Driver _driver;
    private float _driverPollTimer = 0f;

    #endregion

    #region Private Fields

    private WC_FloatingPanel _jogPanel;
    private WC_FloatingPanel _jointPanel;
    private WC_FloatingPanel _messagesPanel;
    private WC_FloatingPanel _programPanel;

    private const string LOG_PREFIX = "[WC_Fairino]";

    #endregion

    #region Unity Lifecycle

    void Update()
    {
        if (_driver) return;
        _driverPollTimer += Time.deltaTime;
        if (_driverPollTimer >= _driverPollInterval)
        {
            _driverPollTimer = 0f;
            var driver = FindFirstObjectByType<FairinoFR20Driver>();
            if (driver)
            {
                Clear();
                _driver = driver;
                Initialize();
            }
        }
    }

    private void Initialize()
    {
        AcquireWidgets();
        ConfigureSupport();
        SubscribeToDriver();
        SubscribeToWidgets();
    }

    void OnDisable()
    {
        Clear();
    }

    private void Clear()
    {
        UnsubscribeFromDriver();
        UnsubscribeFromWidgets();
        ReleaseWidgets();
    }

    #endregion

    #region Private Methods — Widget Lifecycle

    private void AcquireWidgets()
    {
        WidgetStore widgetStore = WidgetStore.Instance;
        FloatingPanelManager panelManager = FloatingPanelManager.Instance;
        // Jog Controller
        var jogController = widgetStore.GetWidget<WC_JogController>();
        if (jogController)
            _jogPanel = panelManager.RequestPanel("Jog Controller", jogController.GetComponent<RectTransform>());
        // Joint Group
        var jointGroup = widgetStore.GetWidget<WC_JointGroup>();
        if (jointGroup)
            _jointPanel = panelManager.RequestPanel("Joints Controller", jointGroup.GetComponent<RectTransform>());
        // Messages
        var messageList = widgetStore.GetWidget<WC_MessageList>();
        if (messageList)
            _messagesPanel = panelManager.RequestPanel("Fairino Messages", messageList.GetComponent<RectTransform>());
        // Program Status
        // var programStatus = widgetStore.GetWidget<WC_ProgramStatus>();
        // _programPanel = panelManager.RequestPanel("Program Status", programStatus.GetComponent<RectTransform>());
    }

    private void ReleaseWidgets()
    {
        if (!WidgetStore.Instance) return;

        if (_jogPanel != null) WidgetStore.Instance.ReturnWidget(_jogPanel.ContentAs<WC_JogController>());
        if (_jointPanel != null) WidgetStore.Instance.ReturnWidget(_jointPanel.ContentAs<WC_JointGroup>());
        if (_messagesPanel != null) WidgetStore.Instance.ReturnWidget(_messagesPanel.ContentAs<WC_MessageList>());
        if (_programPanel != null) WidgetStore.Instance.ReturnWidget(_programPanel.ContentAs<WC_ProgramStatus>());

        _jogPanel = null;
        _jointPanel = null;
        _messagesPanel = null;
        _programPanel = null;
    }

    private void ConfigureSupport()
    {
        // Mark unsupported features for the current driver
        if (_programPanel)
        {
            _programPanel.ContentAs<WC_ProgramStatus>().SetSupported(false, "Program control not yet supported");
        }
        if (_jointPanel)
        {
            MyLogger<WC_Fairino>.StaticLog("Configuring joint panel for Fairino FR20 support.");
            WC_JointGroup jointGroup = _jointPanel.ContentAs<WC_JointGroup>();
            jointGroup.SetSupported();
            jointGroup.ClearJoints();
            jointGroup.AddJointSlider("Joint 1", 0f);
            jointGroup.AddJointSlider("Joint 2", 0f);
            jointGroup.AddJointSlider("Joint 3", 0f);
            jointGroup.AddJointSlider("Joint 4", 0f);
            jointGroup.AddJointSlider("Joint 5", 0f);
            jointGroup.AddJointSlider("Joint 6", 0f);
        }
        if (_jogPanel)
        {
            MyLogger<WC_Fairino>.StaticLog("Configuring jog panel for Fairino FR20 support.");
            _jogPanel.ContentAs<WC_JogController>().SetSupported(true);
        }
    }

    #endregion

    #region Private Methods — Driver Event Handlers

    private void HandleStateUpdated(double[] joints, Vector3 tcpPos, Vector3 tcpRot)
    {
        if (_jointPanel == null || joints == null) return;

        float[] floatJoints = new float[joints.Length];
        for (int i = 0; i < joints.Length; i++)
            floatJoints[i] = (float)joints[i];

        for (int i = 0; i < floatJoints.Length; i++)
        {
            _jointPanel.ContentAs<WC_JointGroup>().GetJointSlider(i).SetValue(floatJoints[i]);
        }
    }

    private void HandleError(int mainCode, int subCode)
    {
        string code = $"{mainCode}.{subCode}";
        string message = $"Error {mainCode} (sub: {subCode})";
        if (_messagesPanel)
            _messagesPanel.ContentAs<WC_MessageList>().AddMessage(MessageType.Error, code, message);
    }

    private void HandleErrorCleared()
    {
        if (_messagesPanel)
            _messagesPanel.ContentAs<WC_MessageList>().ClearByType(MessageType.Error);
    }

    private void HandleConnectionStateChanged(string channel, ManagedConnection.State oldState, ManagedConnection.State newState)
    {
        bool fullyConnected = _driver.IsConnected;

        if (_jogPanel)
            _jogPanel.ContentAs<WC_JogController>().SetInteractable(fullyConnected);
        if (_programPanel)
            _programPanel.ContentAs<WC_ProgramStatus>().SetInteractable(fullyConnected);

        if (_messagesPanel)
        {
            string msgId = $"conn:{channel}";
            if (newState == ManagedConnection.State.Connected)
            {
                _messagesPanel.ContentAs<WC_MessageList>().RemoveMessage(msgId);
            }
            else if (newState == ManagedConnection.State.Failed || newState == ManagedConnection.State.Reconnecting)
            {
                _messagesPanel.ContentAs<WC_MessageList>().AddMessage(
                    MessageType.Warning, msgId, $"{channel}: {newState}");
            }
        }
    }

    private void HandleModeChanged(RobotOperatingMode mode)
    {
        bool canControl = mode == RobotOperatingMode.Auto && _driver.IsConnected;
        if (_jogPanel)
            _jogPanel.ContentAs<WC_JogController>().SetInteractable(canControl);
    }

    private void HandleEmergencyStopChanged(bool stopped)
    {
        if (stopped)
        {
            if (_jogPanel)
                _jogPanel.ContentAs<WC_JogController>().SetInteractable(false);
            if (_messagesPanel)
                _messagesPanel.ContentAs<WC_MessageList>().AddMessage(MessageType.Error, "estop", "Emergency stop active");
        }
        else
        {
            if (_messagesPanel)
                _messagesPanel.ContentAs<WC_MessageList>().RemoveMessage("estop");
        }
    }

    private void HandleCollisionDetected(bool collision)
    {
        if (_messagesPanel)
        {
            if (collision)
                _messagesPanel.ContentAs<WC_MessageList>().AddMessage(MessageType.Warning, "collision", "Collision detected");
            else
                _messagesPanel.ContentAs<WC_MessageList>().RemoveMessage("collision");
        }
    }

    #endregion

    #region Private Methods — Widget Event Handlers

    private void HandleJogRequested(WC_JogController.JogRequest request)
    {
        if (_driver == null) return;

        _driver.PrepareForMotion();

        JogRefFrame refFrame = MapRefFrame(request.ReferenceFrame);
        JogAxis axis = MapAxis(request.Axis);
        double distance = request.Distance * request.Direction;

        int err = _driver.Jog(refFrame, axis, distance);
        if (err != 0)
            Debug.LogWarning($"{LOG_PREFIX} Jog failed: {err}");
    }

    private void HandleJointValueChanged(int jointIndex, float value)
    {
        if (_driver == null) return;

        _driver.PrepareForMotion();

        JogAxis axis = (JogAxis)(jointIndex + 1);
        // TODO: Replace with MoveJ absolute positioning when driver supports it.
        // For now, compute delta from last known position and jog incrementally.
        int err = _driver.Jog(JogRefFrame.Joint, axis, value);
        if (err != 0)
            Debug.LogWarning($"{LOG_PREFIX} Joint move failed: {err}");
    }

    private void HandleClearAllRequested()
    {
        _driver?.ResetErrors();
    }

    private void HandlePlayRequested()
    {
        Debug.Log($"{LOG_PREFIX} Play requested — not yet implemented in driver.");
    }

    private void HandlePauseRequested()
    {
        Debug.Log($"{LOG_PREFIX} Pause requested — not yet implemented in driver.");
    }

    private void HandleStopRequested()
    {
        if (_driver)
        {
            _driver.StopMotion();
            _driver.StopJOG();
        }
    }

    #endregion

    #region Private Methods — Enum Mapping

    private static JogRefFrame MapRefFrame(WC_JogController.RefFrame frame)
    {
        return frame switch
        {
            WC_JogController.RefFrame.Base => JogRefFrame.Base,
            WC_JogController.RefFrame.Tool => JogRefFrame.Tool,
            WC_JogController.RefFrame.Workpiece => JogRefFrame.Workpiece,
            _ => JogRefFrame.Base
        };
    }

    private static JogAxis MapAxis(WC_JogController.Axis axis)
    {
        return axis switch
        {
            WC_JogController.Axis.X => JogAxis.X_J1,
            WC_JogController.Axis.Y => JogAxis.Y_J2,
            WC_JogController.Axis.Z => JogAxis.Z_J3,
            WC_JogController.Axis.RX => JogAxis.RX_J4,
            WC_JogController.Axis.RY => JogAxis.RY_J5,
            WC_JogController.Axis.RZ => JogAxis.RZ_J6,
            _ => JogAxis.X_J1
        };
    }

    #endregion

    #region Private Methods — Subscriptions

    private void SubscribeToDriver()
    {
        if (_driver == null) return;
        _driver.OnStateUpdated += HandleStateUpdated;
        _driver.OnError += HandleError;
        _driver.OnErrorCleared += HandleErrorCleared;
        _driver.OnConnectionStateChanged += HandleConnectionStateChanged;
        _driver.OnModeChanged += HandleModeChanged;
        _driver.OnEmergencyStopChanged += HandleEmergencyStopChanged;
        _driver.OnCollisionDetected += HandleCollisionDetected;
    }

    private void UnsubscribeFromDriver()
    {
        if (_driver == null) return;
        _driver.OnStateUpdated -= HandleStateUpdated;
        _driver.OnError -= HandleError;
        _driver.OnErrorCleared -= HandleErrorCleared;
        _driver.OnConnectionStateChanged -= HandleConnectionStateChanged;
        _driver.OnModeChanged -= HandleModeChanged;
        _driver.OnEmergencyStopChanged -= HandleEmergencyStopChanged;
        _driver.OnCollisionDetected -= HandleCollisionDetected;
    }

    private void SubscribeToWidgets()
    {
        if (_jogPanel != null)
            _jogPanel.ContentAs<WC_JogController>().OnJogRequested += HandleJogRequested;

        if (_jointPanel != null)
            _jointPanel.ContentAs<WC_JointGroup>().OnJointValueChanged += HandleJointValueChanged;

        if (_messagesPanel != null)
            _messagesPanel.ContentAs<WC_MessageList>().OnClearAllRequested += HandleClearAllRequested;

        if (_programPanel != null)
        {
            _programPanel.ContentAs<WC_ProgramStatus>().OnPlayRequested += HandlePlayRequested;
            _programPanel.ContentAs<WC_ProgramStatus>().OnPauseRequested += HandlePauseRequested;
            _programPanel.ContentAs<WC_ProgramStatus>().OnStopRequested += HandleStopRequested;
        }
    }

    private void UnsubscribeFromWidgets()
    {
        if (_jogPanel != null)
            _jogPanel.ContentAs<WC_JogController>().OnJogRequested -= HandleJogRequested;

        if (_jointPanel != null)
            _jointPanel.ContentAs<WC_JointGroup>().OnJointValueChanged -= HandleJointValueChanged;

        if (_messagesPanel != null)
            _messagesPanel.ContentAs<WC_MessageList>().OnClearAllRequested -= HandleClearAllRequested;

        if (_programPanel != null)
        {
            _programPanel.ContentAs<WC_ProgramStatus>().OnPlayRequested -= HandlePlayRequested;
            _programPanel.ContentAs<WC_ProgramStatus>().OnPauseRequested -= HandlePauseRequested;
            _programPanel.ContentAs<WC_ProgramStatus>().OnStopRequested -= HandleStopRequested;
        }
    }

    #endregion
}
