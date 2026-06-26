using TruOS.Features.UI.Joints;
using UnityEngine;
using TruOS.Features.UI.Jogging;
using TruOS.Features.UI.FloatingPanels;
using TruOS.Features.UI.WidgetStores;
using TruOS.Features.Utilities.Logging;
using TruOS.Features.UI.Messages;
using System.Collections;

namespace TruOS.Features.Hardware.UniversalRobots.UI
{
    public class WC_UR : MonoBehaviour
    {
        #region Serialized Fields
        [Header("Dependencies")]
        [SerializeField] private float _driverPollInterval = 0.5f;
        private URDriver _driver;
        private float _driverPollTimer = 0f;
        private Coroutine _programCoroutine;
        #endregion

        #region Private Fields
        private WC_FloatingPanel _jogPanel;
        private WC_FloatingPanel _jointPanel;
        private WC_FloatingPanel _messagesPanel;
        private WC_FloatingPanel _programPanel;

        private float[] _jointAngles;
        private readonly Vector2[] _angleLimits = new Vector2[]
        {
            new(-170f, 170f), new(-260f, 80f), new(-155f, 155f),
            new(-260f, 80f), new(-170f, 170f), new(-170f, 170f),
        };

        private bool _lastConnected = false;
        private bool _lastEmergencyStop = false;
        private bool _lastCollision = false;
        private string _lastSafetyStatus = "";

        private const float JOINT_COMPLETION_TOLERANCE_DEG = 1f;
        private const string LOG_PREFIX = "[WC_UR]";
        #endregion

        #region Unity Lifecycle
        void Update()
        {
            if (_driver == null)
            {
                _driverPollTimer += Time.deltaTime;
                if (_driverPollTimer >= _driverPollInterval)
                {
                    _driverPollTimer = 0f;
                    var driver = FindFirstObjectByType<URDriver>();
                    if (driver != null)
                    {
                        Clear();
                        _driver = driver;
                        Initialize();
                    }
                }
                return;
            }

            PollAndUpdate();
        }

        private void Initialize()
        {
            AcquireWidgets();
            ConfigureSupport();
        }

        void OnDisable() => Clear();

        private void Clear()
        {
            if (_programCoroutine != null)
                StopCoroutine(_programCoroutine);
            ReleaseWidgets();
            _driver = null;
        }
        #endregion

        #region Widget Lifecycle
        private void AcquireWidgets()
        {
            var store = WidgetStore.Instance;
            var panelMgr = FloatingPanelManager.Instance;

            var jog = store.GetWidget<WC_JogController>();
            if (jog) _jogPanel = panelMgr.RequestPanel("Jog Controller", jog.GetComponent<RectTransform>());

            var joints = store.GetWidget<WC_JointGroup>();
            if (joints) _jointPanel = panelMgr.RequestPanel("Joints Controller", joints.GetComponent<RectTransform>());

            var msgs = store.GetWidget<WC_MessageList>();
            if (msgs) _messagesPanel = panelMgr.RequestPanel("UR Messages", msgs.GetComponent<RectTransform>());

            var prog = store.GetWidget<WC_ProgramStatus>();
            if (prog) _programPanel = panelMgr.RequestPanel("Program Status", prog.GetComponent<RectTransform>());
        }

        private void ReleaseWidgets()
        {
            if (WidgetStore.Instance == null) return;

            if (_jogPanel != null) WidgetStore.Instance.ReturnWidget(_jogPanel.ContentAs<WC_JogController>());
            if (_jointPanel != null) WidgetStore.Instance.ReturnWidget(_jointPanel.ContentAs<WC_JointGroup>());
            if (_messagesPanel != null) WidgetStore.Instance.ReturnWidget(_messagesPanel.ContentAs<WC_MessageList>());
            if (_programPanel != null) WidgetStore.Instance.ReturnWidget(_programPanel.ContentAs<WC_ProgramStatus>());

            _jogPanel = _jointPanel = _messagesPanel = _programPanel = null;
        }

        private void ConfigureSupport()
        {
            if (_programPanel != null) _programPanel.SetSupported(true);

            if (_jointPanel != null)
            {
                MyLogger<WC_UR>.StaticLog("Configuring joint panel for UR support.");
                var jointGroup = _jointPanel.ContentAs<WC_JointGroup>();
                _jointPanel.SetSupported(true);
                jointGroup.ClearJoints();
                for (int i = 0; i < _angleLimits.Length; i++)
                {
                    jointGroup.AddJointSlider($"Joint {i + 1}", 0f, _angleLimits[i].x, _angleLimits[i].y);
                }
                jointGroup.SetActionButtonLabel("Apply");
                jointGroup.OnApplyRequested += HandleApplyRequested;
            }

            if (_jogPanel != null)
            {
                MyLogger<WC_UR>.StaticLog("Configuring jog panel for UR support.");
                _jogPanel.SetSupported(true);
                var jog = _jogPanel.ContentAs<WC_JogController>();
                jog.OnJogStartRequested += HandleJogStartRequest;
                jog.OnJogStopRequested += HandleJogStopRequest;
            }

            if (_messagesPanel != null)
            {
                _messagesPanel.ContentAs<WC_MessageList>().OnClearAllRequested += HandleClearAllRequested;
            }

            if (_programPanel != null)
            {
                var prog = _programPanel.ContentAs<WC_ProgramStatus>();
                prog.OnPlayRequested += HandlePlayRequested;
                prog.OnPauseRequested += HandlePauseRequested;
                prog.OnStopRequested += HandleStopRequested;
            }
        }
        #endregion

        #region Polling Updates
        private void PollAndUpdate()
        {
            if (_driver == null || !_driver.IsConnected)
            {
                if (_lastConnected)
                {
                    _lastConnected = false;
                    SetJogInteractable(false);
                    if (_programPanel != null) _programPanel.ContentAs<WC_ProgramStatus>().SetInteractable(false);
                    if (_messagesPanel != null)
                        _messagesPanel.ContentAs<WC_MessageList>().AddMessage(MessageType.Warning, "conn:primary", "Disconnected from robot");
                }
                return;
            }

            if (!_lastConnected)
            {
                _lastConnected = true;
                SetJogInteractable(true);
                if (_programPanel != null) _programPanel.ContentAs<WC_ProgramStatus>().SetInteractable(true);
                if (_messagesPanel != null)
                    _messagesPanel.ContentAs<WC_MessageList>().RemoveMessage("conn:primary");
            }

            var ur = _driver.UrControl;
            if (ur == null) return;

            // Joint angles
            if (_jointAngles == null || _jointAngles.Length != 6)
                _jointAngles = new float[6];
            var jointRad = ur.JointState;
            for (int i = 0; i < 6; i++)
                _jointAngles[i] = (float)(jointRad[i] * Mathf.Rad2Deg);

            if (_jointPanel != null && _programCoroutine == null)
            {
                var jointGroup = _jointPanel.ContentAs<WC_JointGroup>();
                for (int i = 0; i < 6; i++)
                    jointGroup.GetJointSlider(i)?.SetValue(_jointAngles[i]);
            }

            // Safety / error
            string safety = GetSafetyStatusString(ur);
            if (safety != _lastSafetyStatus)
            {
                _lastSafetyStatus = safety;
                if (_messagesPanel != null)
                {
                    var msgs = _messagesPanel.ContentAs<WC_MessageList>();
                    msgs.RemoveMessage("safety");
                    if (safety != "NORMAL")
                        msgs.AddMessage(MessageType.Error, "safety", $"Safety status: {safety}");
                }
            }

            // Emergency stop
            bool estop = ur.SafetyStatusBits.isEmergencyStopped || ur.SafetyStatusBits.isRobotEmergencyStopped;
            if (estop != _lastEmergencyStop)
            {
                _lastEmergencyStop = estop;
                if (_messagesPanel != null)
                {
                    var msgs = _messagesPanel.ContentAs<WC_MessageList>();
                    if (estop)
                        msgs.AddMessage(MessageType.Error, "estop", "Emergency stop active");
                    else
                        msgs.RemoveMessage("estop");
                }
                SetJogInteractable(!estop);
            }

            // Collision (simple heuristics)
            bool collision = ur.SafetyStatusBits.isViolation || ur.TcpForceScalar > 200.0;
            if (collision != _lastCollision)
            {
                _lastCollision = collision;
                if (_messagesPanel != null)
                {
                    var msgs = _messagesPanel.ContentAs<WC_MessageList>();
                    if (collision)
                        msgs.AddMessage(MessageType.Warning, "collision", "Collision detected");
                    else
                        msgs.RemoveMessage("collision");
                }
            }

            // Program state
            UpdateProgramStateDisplay(ur);
        }

        private void SetJogInteractable(bool interactable)
        {
            if (_jogPanel != null)
                _jogPanel.ContentAs<WC_JogController>().SetInteractable(interactable);
        }

        private string GetSafetyStatusString(UrControl ur)
        {
            if (ur.SafetyStatusBits.isProtectiveStopped) return "PROTECTIVE_STOP";
            if (ur.SafetyStatusBits.isSafeguardStopped) return "SAFEGUARD_STOP";
            if (ur.SafetyStatusBits.isEmergencyStopped) return "EMERGENCY_STOP";
            if (ur.SafetyStatusBits.isFault) return "FAULT";
            return "NORMAL";
        }

        private void UpdateProgramStateDisplay(UrControl ur)
        {
            if (_programPanel == null) return;
            var state = ur.RuntimeState;
            var displayState = WC_ProgramStatus.ProgramDisplayState.Stopped;
            if (state == UrControl.Runtime_State.Playing || state == UrControl.Runtime_State.Resuming)
                displayState = WC_ProgramStatus.ProgramDisplayState.Running;
            else if (state == UrControl.Runtime_State.Paused || state == UrControl.Runtime_State.Pausing)
                displayState = WC_ProgramStatus.ProgramDisplayState.Paused;
            _programPanel.ContentAs<WC_ProgramStatus>().SetState(displayState);
        }
        #endregion

        #region Widget Handlers
        private void HandleApplyRequested()
        {
            if (_driver == null || !_driver.IsConnected) return;
            if (_driver.UrControl.RuntimeState == UrControl.Runtime_State.Playing)
            {
                MyLogger<WC_UR>.StaticLogWarning($"{LOG_PREFIX} Cannot move joints while program is running.");
                return;
            }

            var jointGroup = _jointPanel.ContentAs<WC_JointGroup>();
            float[] targetDeg = new float[6];
            for (int i = 0; i < 6; i++)
            {
                var slider = jointGroup.GetJointSlider(i);
                targetDeg[i] = slider != null ? slider.Value : _jointAngles[i];
            }

            float[] targetRad = new float[6];
            for (int i = 0; i < 6; i++)
                targetRad[i] = targetDeg[i] * Mathf.Deg2Rad;

            float velocity = 30f * Mathf.Deg2Rad;   // 30 deg/s
            float acceleration = 60f * Mathf.Deg2Rad;
            (_driver as IArmDriver).MoveJoints(targetRad, velocity, acceleration);
        }

        private void HandleJogStartRequest(WC_JogController.JogRequest request)
        {
            if (_driver == null || !_driver.IsConnected) return;
            if (_driver.UrControl.RuntimeState == UrControl.Runtime_State.Playing) return;

            var tcpPose = _driver.UrControl.TcpPose;
            float step = request.Distance * request.Direction;

            Vector3 newPos = new Vector3((float)tcpPose[0], (float)tcpPose[1], (float)tcpPose[2]);
            Vector3 newRot = new Vector3((float)tcpPose[3], (float)tcpPose[4], (float)tcpPose[5]);

            switch (request.Axis)
            {
                case WC_JogController.Axis.X: newPos.x += step; break;
                case WC_JogController.Axis.Y: newPos.y += step; break;
                case WC_JogController.Axis.Z: newPos.z += step; break;
                case WC_JogController.Axis.RX: newRot.x += step; break;
                case WC_JogController.Axis.RY: newRot.y += step; break;
                case WC_JogController.Axis.RZ: newRot.z += step; break;
            }

            // Convert from UR coordinate system to Unity (see UrDriver.MoveCartesian for logic)
            Vector3 unityPos = new Vector3(-newPos.z, newPos.x, newPos.y);
            Vector3 unityRot = new Vector3(newRot.y * Mathf.Rad2Deg, newRot.z * Mathf.Rad2Deg, -newRot.x * Mathf.Rad2Deg);

            float linearSpeed = 0.2f;
            float angularSpeed = 30f * Mathf.Deg2Rad;
            (_driver as IArmDriver).MoveCartesian(unityPos, unityRot, linearSpeed, angularSpeed, linearSpeed, angularSpeed, true);
        }

        private void HandleJogStopRequest()
        {
            if (_driver != null && _driver.IsConnected)
                (_driver as IArmDriver).Stop();
        }

        private void HandleClearAllRequested()
        {
            if (_driver != null && _driver.UrControl != null)
                _driver.UrControl.UnlockProtectiveStop();
            if (_messagesPanel != null)
                _messagesPanel.ContentAs<WC_MessageList>().ClearByType(MessageType.Error);
        }

        private void HandlePlayRequested()
        {
            if (_driver == null || !_driver.IsConnected) return;
            if (_programCoroutine != null) StopCoroutine(_programCoroutine);
            _programCoroutine = StartCoroutine(RunProgramCoroutine());
        }

        private IEnumerator RunProgramCoroutine()
        {
            string programName = GetSelectedProgram();
            if (string.IsNullOrEmpty(programName))
            {
                MyLogger<WC_UR>.StaticLogWarning($"{LOG_PREFIX} No program selected.");
                yield break;
            }

            bool finished = false;
            bool success = false;
            string errorMsg = "";
            _driver.UrControl.RunUrProgram(programName, (s, msg) =>
            {
                success = s;
                errorMsg = msg;
                finished = true;
            });

            while (!finished)
                yield return null;

            if (!success)
                MyLogger<WC_UR>.StaticLogError($"{LOG_PREFIX} Program failed: {errorMsg}");
            _programCoroutine = null;
        }

        private void HandlePauseRequested()
        {
            if (_driver != null && _driver.IsConnected)
                _driver.UrControl.PauseURProgram();
        }

        private void HandleStopRequested()
        {
            if (_driver != null && _driver.IsConnected)
            {
                _driver.UrControl.StopURProgram();
                _driver.UrControl.StopMoving();
            }
        }

        private string GetSelectedProgram()
        {
            // Extend this to use a dropdown from WC_ProgramStatus if available.
            var ur = _driver != null ? _driver.UrControl : null;
            if (ur != null && ur.URPrograms.Count > 0)
                return ur.URPrograms[0].Name;
            return "";
        }
        #endregion
    }
}