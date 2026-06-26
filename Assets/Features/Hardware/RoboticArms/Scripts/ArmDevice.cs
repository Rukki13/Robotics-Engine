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
            [ExportParameter("Pos", realtimeParameterName = "TcpTransformation", detail = true)] Transformation position, bool moveL)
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
            ArmDriver.MoveCartesian(position.translation, position.rotation, speed, 0.1f, speed, 0.1f, false);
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

        /// <summary>
        /// Linear-move the TCP to a base-frame pose (position in mm, RPY in deg). First solves the IK on
        /// the controller as a reachability gate — if there's no solution the arm is NOT moved — logs the
        /// joint angles, then commands a MoveL. This is a straight-line Cartesian move from the current
        /// pose: make sure the direct path is clear. The blocking RPC runs off the main thread (the caller
        /// threads it).
        /// </summary>
        public void MoveToPose(Vector3 positionMm, Vector3 rotationRpy, float speedPercent, string label, bool moveL)
        {
            if (ArmDriver == null) { UnityEngine.Debug.LogWarning("[ArmDevice] No arm driver — can't move."); return; }

            // Reachability gate: solve IK first so we never enable servos / start a move toward a pose the
            // controller can't reach.
            float[] joints = ArmDriver.GetInverseKinematics(positionMm, rotationRpy);
            if (joints == null || joints.Length < 6)
            {
                UnityEngine.Debug.LogWarning($"[ArmDevice] IK unavailable/failed for {label} — not moving.");
                return;
            }

            UnityEngine.Debug.Log(
                $"[ArmDevice] Moving to {label} @ ({positionMm.x:0.0}, {positionMm.y:0.0}, {positionMm.z:0.0}) mm " +
                $"-> joints (deg) [{joints[0]:0.00}, {joints[1]:0.00}, {joints[2]:0.00}, " +
                $"{joints[3]:0.00}, {joints[4]:0.00}, {joints[5]:0.00}] at {speedPercent:0}%.");

            ArmDriver.MoveCartesian(positionMm, rotationRpy, speedPercent, speedPercent, 0f, 0f, moveL);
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