using System;
using System.Collections.Generic;
using System.Diagnostics;
using TruOS.Features.Hardware.Joints;
using TruOS.Features.TransformationSpaces;
using TruOS.Features;
using UnityEngine;
using static TruOS.Features.Configurable;

namespace TruOS.Features.Hardware.RoboticArms
{
    public class ArmDevice : RobotDevice
    {
        private readonly Stopwatch JogStopwatch = new();

        [Header("Joints")]
        [Configurable(permissionLevel = PermissionLevel.Admin)]
        [SerializeField] private JointDevice[] _joints;
        public IReadOnlyList<JointDevice> Joints => _joints;

        [Header("TCP")]
        [Configurable] private Transform _tcpTransform;

        [RealtimeControll("Linear Jog Velocity", ValueDisplayType.None, delayCutoff = 0.3f)]
        public Transformation TcpVelocity;

        public bool doOnlyDebugTransform = false;

        #region Public Properties
        public IArmDriver ArmDriver { get { return Driver as IArmDriver; } }
        #endregion

        #region Unity Lifecycle
        void Awake()
        {
            for (int i = 0; i < 6; i++)
            {
                _joints[i].Index = i;
            }
        }

        void Update()
        {
            if (_tcpTransform)
            {
                _tcpTransform.SetLocalPositionAndRotation(
                    TcpTransformation.translation,
                    Quaternion.Euler(TcpTransformation.rotation)
                );
            }

            return;
        }
        #endregion

        #region Public Methods
        public override void StopExecution()
        {
            base.StopExecution();
        }

        [ExportFunction("Linear Move")]
        public void MoveCartesian([ExportParameter("Speed")] float speed, [ExportParameter("Blend")] float blend,
            [ExportParameter("Pos", realtimeParameterName = nameof(TcpTransformation), detail = true)] Transformation position)
        {
            PlayerLoopActionManager.main.AddPlayerLoopAction(delegate ()
            {
                GameObject s = new()
                {
                    name = "Debug point "
                };

                s.transform.parent = transform;
                s.transform.SetLocalPositionAndRotation(position.translation, Quaternion.Euler(position.rotation));
            });

            if (doOnlyDebugTransform)
            {
                PlayerLoopActionManager.main.AddPlayerLoopAction(delegate ()
                {
                    GameObject s = new()
                    {
                        name = "Debug point "
                    };
                    s.transform.parent = transform;
                    s.transform.SetLocalPositionAndRotation(position.translation, Quaternion.Euler(position.rotation));
                });
            }
            else
            {
                UnityEngine.Debug.Log("Hellooo!");
                ArmDriver.MoveCartesian(position.translation, position.rotation, speed, 0.1f, speed, 0.1f);
            }
        }

        [ExportFunction("Banana")]
        public void Banana([ExportParameter("Speed")] float speed, [ExportParameter("Blend")] float blend,
            [ExportParameter("Pos", realtimeParameterName = nameof(TcpTransformation), detail = true)] Transformation position)
        {
            UnityEngine.Debug.Log("Hello!");
            ArmDriver.MoveCartesian(position.translation, position.rotation, speed, 0.1f, speed, 0.1f);
        }

        [ExportFunction("Joint Move")]
        public void JointMove([ExportParameter("Speed", detail = true, flow = LayoutElement.Flow.Break, defaultValue = 0.1f)] float speed,
            [ExportParameter("Blend", detail = true, flow = LayoutElement.Flow.Break)] float blend,
            [ExportParameter("Joints", flow = LayoutElement.Flow.Break, detail = true)] float[] jointAngles)
        {
            ArmDriver.MoveJoints(jointAngles, speed, 1);
        }

        [ExportFunction("Play Program")]
        public void PlayProgram([ExportParameter("Name", ExportParameter.DisplayType.Dropdown, flow = LayoutElement.Flow.Inline)] string programName)
        {
            ArmDriver.PlayProgram(programName);
        }

        [ExportFunction("Reset")]
        public void Reset()
        {
            ArmDriver.Reset();
        }
        #endregion
    }

    #region Types
    enum JogType
    {
        JointVel,
        JointTarget,
        CartVel,
        CartTarget,
    }
    #endregion
}