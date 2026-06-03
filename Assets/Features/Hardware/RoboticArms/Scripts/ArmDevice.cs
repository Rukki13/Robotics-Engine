using System;
using System.Collections.Generic;
using System.Diagnostics;
using TruOS.Features.Hardware.Joints;
using UnityEngine;
using TruOS.Shared;
using static TruOS.Shared.Configurable;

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
        [SerializeField] private Transform _tcpTransform;

        [RealtimeControll("Linear Jog Velocity", ValueDisplayType.None, delayCutoff = 0.3f)]
        public Transformation TcpVelocity;

        public bool doOnlyDebugTransform = false;

        #region Public Properties
        public IArmDriver ArmDriver { get { return Driver as IArmDriver; } }
        #endregion

        #region Unity Lifecycle
        void Update()
        {
            for (int i = 0; i < _joints.Length; i++)
            {
                _joints[i].Angle = ArmDriver.Angles[i];
            }

            if (_tcpTransform)
            {
                _tcpTransform.SetLocalPositionAndRotation(
                    ArmDriver.TcpPosition *0.01f,
                    Quaternion.Euler(ArmDriver.TcpEuler)
                );
            }
        }
        #endregion

        #region Public Methods
        public override void StopExecution()
        {
            base.StopExecution();
        }

        [ExportFunction("Linear Move")]
        public void MoveCartesian([ExportParameter("Speed")] float speed, [ExportParameter("Blend")] float blend,
            [ExportParameter("Pos", realtimeParameterName = "TcpTransformation", detail = true)] Transformation position)
        {

            // PlayerLoopActionManager.main.AddPlayerLoopAction(delegate ()
            // {
            //     GameObject s = new()
            //     {
            //         name = "Debug point "
            //     };

            //     s.transform.parent = transform;
            //     s.transform.SetLocalPositionAndRotation(position.translation, Quaternion.Euler(position.rotation));
            // });

            // if (doOnlyDebugTransform)
            // {
            //     PlayerLoopActionManager.main.AddPlayerLoopAction(delegate ()
            //     {
            //         GameObject s = new()
            //         {
            //             name = "Debug point "
            //         };
            //         s.transform.parent = transform;
            //         s.transform.SetLocalPositionAndRotation(position.translation, Quaternion.Euler(position.rotation));
            //     });
            // }
            // else
            // {
            //     UnityEngine.Debug.Log("Hellooo!");
            //     ArmDriver.MoveCartesian(position.translation, position.rotation, speed, 0.1f, speed, 0.1f);
            // }
        }

        [ExportFunction("Banana")]
        public void Banana([ExportParameter("Speed")] float speed, [ExportParameter("Blend")] float blend,
            [ExportParameter("Pos", realtimeParameterName = "TcpTransformation", detail = true)] Transformation position)
        {
            UnityEngine.Debug.Log("Hello!");
            ArmDriver.MoveCartesian(position.translation, position.rotation, speed, 0.1f, speed, 0.1f);
        }

        [ExportFunction("Joint Move")]
        public void JointMove([ExportParameter("Speed", detail = true, defaultValue = 0.1f)] float speed,
            [ExportParameter("Blend", detail = true)] float blend,
            [ExportParameter("Joints", detail = true)] float[] jointAngles)
        {
            ArmDriver.MoveJoints(jointAngles, speed, 1);
        }

        [ExportFunction("Play Program")]
        public void PlayProgram([ExportParameter("Name", ExportParameter.DisplayType.Dropdown)] string programName)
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