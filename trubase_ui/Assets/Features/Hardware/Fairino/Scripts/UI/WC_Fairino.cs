using TruOS.Shared.Utilities.Logging;
using TruOS.Shared.Features.Utilities.Connections;
using TruOS.Features.UI.FloatingPanels;
using TruOS.Features.UI.Joints;
using TruOS.Features.UI.WidgetStores;
using UnityEngine;
using TruOS.Features.UI.Jogging;
using TruOS.Features.UI.Messages;

namespace TruOS.Features.Hardware.Fairino.UI
{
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

        private float[] _jointAngles;
        private float[] _jointTargets;
        private Vector2[] _angleLimits = new Vector2[]
        {
        new(-170f, 170f),
        new(-260f, 80f),
        new(-155f, 155f),
        new(-260f, 80f),
        new(-170f, 170f),
        new(-170f, 170f),
        };
        private bool _isJogging;

        private const float JointCompletionToleranceDeg = 1f;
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
            {
                _jogPanel = panelManager.RequestPanel("Jog Controller", jogController.GetComponent<RectTransform>());
            }
            // Joint Group
            var jointGroup = widgetStore.GetWidget<WC_JointGroup>();
            if (jointGroup)
            {
                _jointPanel = panelManager.RequestPanel("Joints Controller", jointGroup.GetComponent<RectTransform>());
            }
            // Messages
            var messageList = widgetStore.GetWidget<WC_MessageList>();
            if (messageList)
            {
                _messagesPanel = panelManager.RequestPanel("Fairino Messages", messageList.GetComponent<RectTransform>());
            }
            // Program Status
            var programStatus = widgetStore.GetWidget<WC_ProgramStatus>();
            if (programStatus)
            {
                _programPanel = panelManager.RequestPanel("Program Status", programStatus.GetComponent<RectTransform>());
            }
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
            if (_programPanel)
            {
                _programPanel.SetSupported(true);
            }
            if (_jointPanel)
            {
                MyLogger<WC_Fairino>.StaticLog("Configuring joint panel for Fairino FR20 support.");
                WC_JointGroup jointGroup = _jointPanel.ContentAs<WC_JointGroup>();
                _jointPanel.SetSupported(true);
                jointGroup.ClearJoints();
                for (int i = 0; i < _angleLimits.Length; i++)
                {
                    string jointName = $"Joint {i + 1}";
                    float initialValue = 0f;
                    float minValue = _angleLimits[i].x;
                    float maxValue = _angleLimits[i].y;
                    jointGroup.AddJointSlider(jointName, initialValue, minValue, maxValue);
                }
                jointGroup.SetActionButtonLabel("Apply");
            }
            if (_jogPanel)
            {
                MyLogger<WC_Fairino>.StaticLog("Configuring jog panel for Fairino FR20 support.");
                _jogPanel.SetSupported(true);
            }
        }

        #endregion

        #region Private Methods — Driver Event Handlers

        private void HandleStateUpdated(double[] joints, Vector3 tcpPos, Vector3 tcpRot)
        {
            if (joints == null) return;

            // Always keep a fresh copy of actual angles for delta computation
            if (_jointAngles == null || _jointAngles.Length != joints.Length)
                _jointAngles = new float[joints.Length];
            for (int i = 0; i < joints.Length; i++)
                _jointAngles[i] = (float)joints[i];

            // Update slider display only when not jogging toward a target
            if (_jointPanel != null && !_isJogging)
            {
                WC_JointGroup jointGroup = _jointPanel.ContentAs<WC_JointGroup>();
                for (int i = 0; i < joints.Length; i++)
                    jointGroup.GetJointSlider(i)?.SetValue(_jointAngles[i]);
            }

            // Auto-complete: release lock once all joints have reached their targets
            if (_isJogging && _jointTargets != null)
            {
                bool allReached = true;
                for (int i = 0; i < _jointTargets.Length && i < _jointAngles.Length; i++)
                {
                    if (Mathf.Abs(_jointAngles[i] - _jointTargets[i]) > JointCompletionToleranceDeg)
                    {
                        allReached = false;
                        break;
                    }
                }
                if (allReached)
                    FinishJog();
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

        private void HandleJogStartRequest(WC_JogController.JogRequest request)
        {
            if (_driver == null) return;

            _driver.PrepareForMotion();

            JogRefFrame refFrame = MapRefFrame(request.ReferenceFrame);
            JogAxis axis = MapAxis(request.Axis);
            double distance = request.Distance * request.Direction;

            int err = _driver.Jog(refFrame, axis, distance);
            if (err != 0)
                MyLogger<WC_Fairino>.StaticLogWarning($"{LOG_PREFIX} Jog failed: {err}");
        }

        private void HandleJogStopRequest()
        {
            if (_driver == null) return;

            int err = _driver.StopJOG();
            if (err != 0)
                MyLogger<WC_Fairino>.StaticLogWarning($"{LOG_PREFIX} Stop jog failed: {err}");
        }

        private void HandleApplyRequested()
        {
            if (_driver == null) return;

            if (_isJogging)
            {
                _driver.StopJOG();
                FinishJog();
                return;
            }

            if (_jointAngles == null || _jointPanel == null) return;

            WC_JointGroup jointGroup = _jointPanel.ContentAs<WC_JointGroup>();

            // Snapshot slider values as targets
            _jointTargets = new float[_jointAngles.Length];
            for (int i = 0; i < _jointTargets.Length; i++)
            {
                var slider = jointGroup.GetJointSlider(i);
                _jointTargets[i] = slider != null ? slider.Value : _jointAngles[i];
            }

            int prepErr = _driver.PrepareForMotion();
            if (prepErr != 0)
            {
                MyLogger<WC_Fairino>.StaticLogWarning($"{LOG_PREFIX} PrepareForMotion failed: {prepErr}");
                return;
            }

            bool anyJogSent = false;
            for (int i = 0; i < _jointTargets.Length; i++)
            {
                float delta = _jointTargets[i] - _jointAngles[i];
                if (Mathf.Abs(delta) < 0.5f) continue;

                // TODO: Replace with MoveJ absolute positioning when driver supports it.
                JogAxis axis = (JogAxis)(i + 1);
                int err = _driver.Jog(JogRefFrame.Joint, axis, delta);
                if (err != 0)
                    MyLogger<WC_Fairino>.StaticLogWarning($"{LOG_PREFIX} Joint {i + 1} jog failed: {err}");
                else
                    anyJogSent = true;
            }

            if (anyJogSent)
            {
                _isJogging = true;
                jointGroup.LockAll();
                jointGroup.SetActionButtonLabel("Abort");
            }
        }

        private void FinishJog()
        {
            _isJogging = false;
            _jointTargets = null;

            if (_jointPanel != null)
            {
                WC_JointGroup jointGroup = _jointPanel.ContentAs<WC_JointGroup>();
                jointGroup.UnlockAll();
                jointGroup.SetActionButtonLabel("Apply");
            }
        }

        private void HandleClearAllRequested()
        {
            if (_driver)
                _driver.ResetErrors();
        }

        private void HandleProgramStateChanged(RobotProgramState state)
        {
            if (_programPanel == null) return;
            var displayState = state switch
            {
                RobotProgramState.Running => WC_ProgramStatus.ProgramDisplayState.Running,
                RobotProgramState.Paused => WC_ProgramStatus.ProgramDisplayState.Paused,
                _ => WC_ProgramStatus.ProgramDisplayState.Stopped,
            };
            _programPanel.ContentAs<WC_ProgramStatus>().SetState(displayState);
        }

        private void HandlePlayRequested()
        {
            if (_driver == null) return;
            int err = _driver.ProgramRun();
            if (err != 0)
                MyLogger<WC_Fairino>.StaticLogWarning($"{LOG_PREFIX} ProgramRun failed: {err}");
        }

        private void HandlePauseRequested()
        {
            if (_driver == null) return;
            int err = _driver.ProgramPause();
            if (err != 0)
                MyLogger<WC_Fairino>.StaticLogWarning($"{LOG_PREFIX} ProgramPause failed: {err}");
        }

        private void HandleStopRequested()
        {
            if (_driver == null) return;
            int err = _driver.ProgramStop();
            if (err != 0)
                MyLogger<WC_Fairino>.StaticLogWarning($"{LOG_PREFIX} ProgramStop failed: {err}");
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
            HandleStateUpdated(_driver.JointsDeg, _driver.TCPPosition, _driver.TCPRotation);
            _driver.OnError += HandleError;
            _driver.OnErrorCleared += HandleErrorCleared;
            _driver.OnConnectionStateChanged += HandleConnectionStateChanged;
            _driver.OnModeChanged += HandleModeChanged;
            _driver.OnEmergencyStopChanged += HandleEmergencyStopChanged;
            _driver.OnCollisionDetected += HandleCollisionDetected;
            _driver.OnProgramStateChanged += HandleProgramStateChanged;
            HandleProgramStateChanged(_driver.ProgramState);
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
            _driver.OnProgramStateChanged -= HandleProgramStateChanged;
        }

        private void SubscribeToWidgets()
        {
            if (_jogPanel != null)
            {
                _jogPanel.ContentAs<WC_JogController>().OnJogStartRequested += HandleJogStartRequest;
                _jogPanel.ContentAs<WC_JogController>().OnJogStopRequested += HandleJogStopRequest;
            }

            if (_jointPanel != null)
                _jointPanel.ContentAs<WC_JointGroup>().OnApplyRequested += HandleApplyRequested;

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
            if (_jogPanel)
            {
                _jogPanel.ContentAs<WC_JogController>().OnJogStartRequested -= HandleJogStartRequest;
                _jogPanel.ContentAs<WC_JogController>().OnJogStopRequested -= HandleJogStopRequest;
            }

            if (_jointPanel)
                _jointPanel.ContentAs<WC_JointGroup>().OnApplyRequested -= HandleApplyRequested;

            if (_messagesPanel)
                _messagesPanel.ContentAs<WC_MessageList>().OnClearAllRequested -= HandleClearAllRequested;

            if (_programPanel)
            {
                _programPanel.ContentAs<WC_ProgramStatus>().OnPlayRequested -= HandlePlayRequested;
                _programPanel.ContentAs<WC_ProgramStatus>().OnPauseRequested -= HandlePauseRequested;
                _programPanel.ContentAs<WC_ProgramStatus>().OnStopRequested -= HandleStopRequested;
            }
        }

        #endregion
    }
}