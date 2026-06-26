using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using TruOS.Features.Hardware.RoboticArms;
using TruOS.Features.TransformationSpaces;
using TruOS.Features;
using UnityEngine;
using TruOS.Shared;
using TruOS.Features.Hardware.Executables;


namespace TruOS.Features.Hardware.UniversalRobots
{
    public class URDriver : Driver, IArmDriver
    {
        [Configurable]
        public string _urIp;

        // Not sure if ArmDevice needed
        [Configurable]
        public ArmDevice arm;

        [Realtime(Realtime.RealtimeLevel.Always)]
        [RealtimeControll("FreeDrive", ValueDisplayType.Slider)]
        public bool freeDrive;
        bool _freeDrive;

        public List<RobotProgram> RobotPrograms => _ur.URPrograms;

        public UrControl UrControl => _ur;

        private UrControl _ur;

        // standard: 0-7, configurable: 8-15, tool: 16,17
        private bool[] inputs = new bool[18];
        private bool[] outputs = new bool[18];

        public bool IsConnected => _ur != null && _ur.isConnected;

        [SerializeField] private TransformationSpace _transformationSpace;
        public TransformationSpace TransformationSpace => _transformationSpace;

        [Header("RTDE Registers")]
        [SerializeField] private RtdeClient.RtdeInputVariable[] _inputDoubleRegisters;
        [SerializeField] private RtdeClient.RtdeInputVariable[] _inputIntRegisters;
        [SerializeField] private RtdeClient.RtdeRequestableData[] _outputIntRegisters;
        [SerializeField] private RtdeClient.RtdeRequestableData[] _outputDoubleRegisters;

        [SerializeField] private Transform _tcpTransform;
        public Transform TCPTransform => _tcpTransform;

        public Vector3 TcpPosition { get; private set; }
        public Vector3 TcpEuler { get; private set; }

        public float[] Angles => throw new NotImplementedException();

        [SerializeField] private bool _liveMoveTCP;
        private float _liveMoveTCP_Timer;

        void Start()
        {
            Initialize();
        }

        [ExportFunction("Initialize")]
        public override void Initialize()
        {
            IPAddress ip = IPAddress.Parse(_urIp);
            _ur = new(ip, true, true, false, false, BuildInputRecipe(), BuildOutputRegisters());
            _ur.Start();
        }

        private RtdeClient.RtdeInputVariable[] BuildInputRecipe()
        {
            var vars = new List<RtdeClient.RtdeInputVariable>();
            if (_inputDoubleRegisters != null) vars.AddRange(_inputDoubleRegisters);
            if (_inputIntRegisters != null) vars.AddRange(_inputIntRegisters);
            return vars.Count > 0 ? vars.ToArray() : null;
        }

        private RtdeClient.RtdeRequestableData[] BuildOutputRegisters()
        {
            var regs = new List<RtdeClient.RtdeRequestableData>();
            if (_outputIntRegisters != null) regs.AddRange(_outputIntRegisters);
            if (_outputDoubleRegisters != null) regs.AddRange(_outputDoubleRegisters);
            return regs.Count > 0 ? regs.ToArray() : null;
        }

        public void WriteIntRegister(int registerNumber, int value)
        {
            if (!Enum.TryParse($"input_int_register_{registerNumber}", out RtdeClient.RtdeInputVariable variable))
            {
                Debug.LogWarning($"URDriver: input_int_register_{registerNumber} is not a valid input variable.");
                return;
            }
            _ur.WriteInputRegister(variable, value);
        }

        public void WriteDoubleRegister(int registerNumber, double value)
        {
            if (!Enum.TryParse($"input_double_register_{registerNumber}", out RtdeClient.RtdeInputVariable variable))
            {
                Debug.LogWarning($"URDriver: input_double_register_{registerNumber} is not a valid input variable.");
                return;
            }
            _ur.WriteInputDouble(variable, value);
        }

        public int ReadOutputIntRegister(int registerNumber)
        {
            if (!Enum.TryParse($"output_int_register_{registerNumber}", out RtdeClient.RtdeRequestableData key))
            {
                Debug.LogWarning($"URDriver: output_int_register_{registerNumber} is not valid.");
                return int.MinValue;
            }
            return _ur.ReadOutputInt(key);
        }

        public async UniTask WaitForTCPAtTarget(Vector3 targetPosition, Quaternion targetRotation,
            float positionTolerance = 0.003f, float rotationToleranceDeg = 0.5f,
            CancellationToken ct = default)
        {
            while (true)
            {
                ct.ThrowIfCancellationRequested();

                float posDist = Vector3.Distance(_tcpTransform.position, targetPosition);
                float rotDist = Quaternion.Angle(_tcpTransform.rotation, targetRotation);

                if (posDist <= positionTolerance && rotDist <= rotationToleranceDeg)
                    return;
                Debug.Log($"Waiting for TCP to reach target. Position error: {posDist:F4} m, Rotation error: {rotDist:F2} deg");

                await Task.Delay(250, ct);
            }
        }

        [SerializeField] private Transform _tcpHandleT;
        [UnityEngine.ContextMenu("Move To Handle (Ignore Handle Rot)")]
        private void MoveTCPToHandleIgnoreRot()
        {
            Vector3 pos = _transformationSpace.InverseTransformPoint(_tcpHandleT.position);
            // Vector3 rot = _transformationSpace.InverseTransformDirection(_tcpHandleT.rotation.eulerAngles);
            Vector3 rot = TcpEuler;
            _ur.MoveL_BaseSpace(pos.x, pos.y, pos.z, rot.x, rot.y, rot.z, 0.1f, 0.1f);
        }

        [UnityEngine.ContextMenu("Move To Handle")]
        private void MoveTCPToHandle()
        {
            Vector3 pos = _transformationSpace.InverseTransformPoint(_tcpHandleT.position);
            // Vector3 rot = _transformationSpace.InverseTransformDirection(_tcpHandleT.rotation.eulerAngles);
            Quaternion handleRot = _tcpHandleT.rotation;
            Quaternion handleRotRobot = _transformationSpace.InverseTransformRotation(handleRot);
            Vector3 rot = QuaternionToURRotation(handleRotRobot);
            _ur.MoveL_BaseSpace(pos.x, pos.y, pos.z, rot.x, rot.y, rot.z, 0.1f, 0.1f);
        }

        // public async void MoveL_BaseSpace(Vector3 positionUnitySpace, float eulerAngleZ)
        // {
        //     Vector3 localPos = _transformationSpace.InverseTransformPoint(position);
        //     float rzRad = eulerAngleZ * Mathf.Deg2Rad;
        //     Debug.Log($"Current Rz: {TCPRotation.z} rad, Desired Rz: {eulerAngleZ} rad");
        //     Vector3 localRot = new(TCPRotation.x, TCPRotation.y, rzRad);
        //     _ur.MoveL_BaseSpace(localPos.x, localPos.y, localPos.z, localRot.x, localRot.y, localRot.z, 0.1f, 0.1f);
        // }

        /// <param name="position">In Unity space</param>
        /// <param name="eulerAngleZ">In Unity Space, in degrees</param>
        public async void MoveL_BaseSpace(Vector3 position)
        {
            // Position conversion
            Vector3 robotPos = _transformationSpace.InverseTransformPoint(position);

            _ur.MoveL_BaseSpace(robotPos.x, robotPos.y, robotPos.z,
                                TcpEuler.x, TcpEuler.y, TcpEuler.z,
                                0.1f, 0.1f);
        }

        /// <param name="position">In Unity space</param>
        /// <param name="forward">In Unity space</param>
        /// <param name="up">In Unity space</param>
        public async void MoveL_BaseSpace(Vector3 position, Vector3 forward, Vector3 up)
        {
            // Position conversion
            Vector3 robotPos = _transformationSpace.InverseTransformPoint(position);
            Quaternion worldRot = Quaternion.LookRotation(forward, up);
            Quaternion robotRot = _transformationSpace.InverseTransformRotationCorrected(worldRot);
            Vector3 targetRotVec = QuaternionToURRotation(robotRot);

            _ur.MoveL_BaseSpace(robotPos.x, robotPos.y, robotPos.z,
                                targetRotVec.x, targetRotVec.y, targetRotVec.z,
                                0.1f, 0.1f);
        }

        /// <param name="position">In Unity space</param>
        /// <param name="eulerAngleZ">In Unity Space, in degrees</param>
        public async void MoveL_BaseSpace(Vector3 position, float eulerAngleZ)
        {
            // Position conversion
            Vector3 robotPos = _transformationSpace.InverseTransformPoint(position);

            // Desired world yaw as a rotation around world up
            Quaternion worldYawRot = Quaternion.AngleAxis(eulerAngleZ, Vector3.up);

            // Current TCP orientation in Unity world
            Quaternion currentWorldRot = _tcpTransform.rotation;

            // Remove current yaw component to get a "base" orientation with zero yaw in world
            // (this preserves roll/pitch relative to world)
            Vector3 worldForward = currentWorldRot * Vector3.forward;
            float currentWorldYaw = Mathf.Atan2(worldForward.x, worldForward.z) * Mathf.Rad2Deg;
            Quaternion worldNoYaw = Quaternion.Inverse(Quaternion.AngleAxis(currentWorldYaw, Vector3.up)) * currentWorldRot;

            // Apply desired yaw
            Quaternion targetWorldRot = worldYawRot * worldNoYaw;

            // Convert to robot frame
            Quaternion targetRobotRot = _transformationSpace.InverseTransformRotation(targetWorldRot);

            // Convert quaternion to UR rotation vector
            Vector3 targetRotVec = QuaternionToURRotation(targetRobotRot);

            _ur.MoveL_BaseSpace(robotPos.x, robotPos.y, robotPos.z,
                                targetRotVec.x, targetRotVec.y, targetRotVec.z,
                                0.1f, 0.1f);
        }

        public async void MoveL_BaseSpace(Vector3 position, float eulerAngleZ, float eulerAngleX)
        {
            // Position conversion
            Vector3 robotPos = _transformationSpace.InverseTransformPoint(position);

            // Desired world yaw as a rotation around world up
            Quaternion worldYawRot = Quaternion.AngleAxis(eulerAngleZ, Vector3.up);

            // Current TCP orientation in Unity world
            Quaternion currentWorldRot = _tcpTransform.rotation;

            // Remove current yaw component to get a "base" orientation with zero yaw in world
            // (preserves roll/pitch relative to world)
            Vector3 worldForward = currentWorldRot * Vector3.forward;
            Vector3 worldRight = currentWorldRot * Vector3.right;
            float currentWorldYaw = Mathf.Atan2(worldForward.x, worldForward.z) * Mathf.Rad2Deg;
            Quaternion worldNoYaw = Quaternion.Inverse(Quaternion.AngleAxis(currentWorldYaw, Vector3.up)) * currentWorldRot;

            // Apply desired yaw, then an extra rotation around the TCP's local X axis (tool-relative roll)
            Quaternion targetWorldRot = worldYawRot * worldNoYaw * Quaternion.AngleAxis(eulerAngleX, Vector3.right);

            // Convert to robot frame
            Quaternion targetRobotRot = _transformationSpace.InverseTransformRotation(targetWorldRot);

            // Convert quaternion to UR rotation vector (no overwriting of any component)
            Vector3 targetRotVec = QuaternionToURRotation(targetRobotRot);

            _ur.MoveL_BaseSpace(robotPos.x, robotPos.y, robotPos.z,
                                targetRotVec.x, targetRotVec.y, targetRotVec.z,
                                0.1f, 0.1f);
        }

        public static Vector3 RotVecToEulerRad(float rx, float ry, float rz)
        {
            float theta = Mathf.Sqrt(rx * rx + ry * ry + rz * rz);

            // Identity rotation
            if (theta < 1e-6f)
                return Vector3.zero;

            float kx = rx / theta;
            float ky = ry / theta;
            float kz = rz / theta;

            // Rodrigues formula to get rotation matrix
            float sinTheta = Mathf.Sin(theta);
            float cosTheta = Mathf.Cos(theta);
            float oneMinusCos = 1f - cosTheta;

            // Compute R = I + sinθ * K + (1-cosθ) * K²
            float r11 = 1f + oneMinusCos * (kx * kx - 1f);
            float r12 = -kz * sinTheta + oneMinusCos * kx * ky;
            float r13 = ky * sinTheta + oneMinusCos * kx * kz;

            float r21 = kz * sinTheta + oneMinusCos * kx * ky;
            float r22 = 1f + oneMinusCos * (ky * ky - 1f);
            float r23 = -kx * sinTheta + oneMinusCos * ky * kz;

            float r31 = -ky * sinTheta + oneMinusCos * kx * kz;
            float r32 = kx * sinTheta + oneMinusCos * ky * kz;
            float r33 = 1f + oneMinusCos * (kz * kz - 1f);

            // Extract ZYX Euler angles (roll, pitch, yaw)
            float pitch = Mathf.Asin(-r31);                         // safe asin
            float cosPitch = Mathf.Cos(pitch);

            float roll, yaw;
            if (Mathf.Abs(cosPitch) > 1e-6f)
            {
                roll = Mathf.Atan2(r21, r11);
                yaw = Mathf.Atan2(r32, r33);
            }
            else
            {
                // Gimbal lock case (cosPitch ≈ 0). Choose roll = 0, yaw = atan2(r12, r22)
                roll = 0f;
                yaw = Mathf.Atan2(r12, r22);
            }

            return new Vector3(roll, pitch, yaw);   // x=roll, y=pitch, z=yaw
        }

        /// <summary>
        /// Converts ZYX Euler angles (roll, pitch, yaw) in radians to UR rotation vector.
        /// </summary>
        public static Vector3 EulerToRotVec(float roll, float pitch, float yaw)
        {
            // Compute ZYX rotation matrix: Rz(yaw) * Ry(pitch) * Rx(roll)
            float cY = Mathf.Cos(yaw);
            float sY = Mathf.Sin(yaw);
            float cP = Mathf.Cos(pitch);
            float sP = Mathf.Sin(pitch);
            float cR = Mathf.Cos(roll);
            float sR = Mathf.Sin(roll);

            float r11 = cY * cP;
            float r12 = cY * sP * sR - sY * cR;
            float r13 = cY * sP * cR + sY * sR;

            float r21 = sY * cP;
            float r22 = sY * sP * sR + cY * cR;
            float r23 = sY * sP * cR - cY * sR;

            float r31 = -sP;
            float r32 = cP * sR;
            float r33 = cP * cR;

            // Convert matrix to rotation vector (axis * angle)
            float trace = r11 + r22 + r33;
            float theta = Mathf.Acos((trace - 1f) * 0.5f);

            if (theta < 1e-6f)
                return Vector3.zero;

            float sinTheta = Mathf.Sin(theta);
            float factor = theta / (2f * sinTheta);

            float rx = (r32 - r23) * factor;
            float ry = (r13 - r31) * factor;
            float rz = (r21 - r12) * factor;

            return new Vector3(rx, ry, rz);
        }

        /// <summary>
        /// Given current UR rotation vector (rx, ry, rz) and a desired absolute yaw angle (radians),
        /// returns a new rotation vector that keeps the same roll and pitch but rotates only about world Z.
        /// </summary>
        public static Vector3 KeepRollPitchSetYaw(float curRx, float curRy, float curRz, float desiredYaw)
        {
            // Step 1: current Euler angles from rotation vector
            Vector3 euler = RotVecToEulerRad(curRx, curRy, curRz);
            float roll = euler.x;
            float pitch = euler.y;
            // current yaw is ignored, we set desired one

            // Step 2: new Euler angles
            Vector3 newEuler = new(roll, pitch, desiredYaw);

            // Step 3: convert back to rotation vector
            return EulerToRotVec(newEuler.x, newEuler.y, newEuler.z);
        }

        public UrControl.Runtime_State RuntimeState;
        
        protected override void Update()
        {
            if (_ur != null)
            {
                if (_ur.DigitalOutput.Length >= 18)
                {
                    Array.Copy(_ur.DigitalOutput, outputs, 18);
                }
                if (_ur.DigitalInput.Length >= 18)
                {
                    Array.Copy(_ur.DigitalInput, inputs, 18);
                }

                if (arm == null)
                {
                    Debug.LogWarning("[UrDriver] _ur is connected but 'arm' reference is null - joint angles will not update. Assign the ArmDevice in the Inspector.");
                }
                else
                {
                    for (int i = 0; i < 6; i++)
                    {
                        arm.Joints[i].Angle = (float)_ur.JointState[i] * Mathf.Rad2Deg;
                    }
                }
                var tcpArray = _ur.TcpPose.Select(val => (float)val).ToArray();
                //Quaternion rot = URRotationToQuaternion(tcpArray[Mathf.Abs(asdfasdf.x)] * Mathf.Sign(asdfasdf.x), tcpArray[Mathf.Abs(asdfasdf.y)] * Mathf.Sign(asdfasdf.y), tcpArray[Mathf.Abs(asdfasdf.z)] * Mathf.Sign(asdfasdf.z));

                TcpEuler = new Vector3(tcpArray[3], tcpArray[4], tcpArray[5]);
                var rot = URRotationToQuaternion(TcpEuler.x, TcpEuler.y, TcpEuler.z);
                TcpPosition = new Vector3(tcpArray[0], tcpArray[1], tcpArray[2]);
                if (_tcpTransform)
                {
                    _tcpTransform.position = _transformationSpace.TransformPoint(TcpPosition);
                    Quaternion robotBaseRot = URRotationToQuaternion(TcpEuler.x, TcpEuler.y, TcpEuler.z);
                    Quaternion unityWorldRot = _transformationSpace.TransformRotation(robotBaseRot);
                    _tcpTransform.rotation = unityWorldRot;
                }

                //Quaternion rotUnity = new Quaternion(rot.x, -rot.y, -rot.z, rot.w);
                Quaternion rotUnity = new(-rot.y, -rot.z, rot.x, rot.w);

                var urPos = new Vector3(-TcpPosition[2], TcpPosition[0], TcpPosition[1]);

                var unityRot = Quaternion.Euler(rotUnity.eulerAngles);
                //new Quaternion(-rot.y, -rot.z, rot.x, rot.w);
                var urRot = QuaternionToURRotation(new Quaternion(unityRot.z, -unityRot.x, -unityRot.y, unityRot.w));

                if (_freeDrive != freeDrive)
                {
                    if (freeDrive)
                    {
                        _ur.StartFreedrive();
                    }
                    else
                    {
                        _ur.StopFreedrive();
                    }
                    _freeDrive = freeDrive;

                }

                //int[][] indices = new int[][] {
                //    new int[]{0,1,2},
                //    new int[]{0,2,1},
                //    new int[]{1,0,2},
                //    new int[]{1,2,0},
                //    new int[]{2,1,0},
                //    new int[]{2,0,1},
                //};
                //int[][] signs = new int[][] {
                //    new int[]{ 1, 1, 1, 1},
                //    new int[]{ 1, 1, 1,-1},
                //    new int[]{ 1, 1,-1, 1},
                //    new int[]{ 1, 1,-1,-1},
                //    new int[]{ 1,-1, 1, 1},
                //    new int[]{ 1,-1, 1,-1},
                //    new int[]{ 1,-1,-1, 1},
                //    new int[]{ 1,-1,-1,-1},
                //    new int[]{-1, 1, 1, 1},
                //    new int[]{-1, 1, 1,-1},
                //    new int[]{-1, 1,-1, 1},
                //    new int[]{-1, 1,-1,-1},
                //    new int[]{-1,-1, 1, 1},
                //    new int[]{-1,-1, 1,-1},
                //    new int[]{-1,-1,-1, 1},
                //    new int[]{-1,-1,-1,-1},
                //};
                //
                //int z = 0;
                //
                //
                //for (int i = 0; i < indices.Length; i++) {
                //    rot = URRotationToQuaternion(tcpArray[3], tcpArray[4], tcpArray[5]);
                //
                //    for (int j = 0; j < signs.Length; j++) {
                //        asdfasdfasdf[z].localPosition = tcpPos;
                //
                //        rotUnity = new Quaternion(rot[indices[i][0]] * signs[j][0], rot[indices[i][1]] * signs[j][1], rot[indices[i][2]] * signs[j][2], rot.w * signs[j][3]);
                //        asdfasdfasdf[z].localRotation = rotUnity;
                //
                //        Debug.Log("UR Trans " + z + ": "+ (indices[i][0] + "" + signs[j][0]) + ", " + (indices[i][1] + "" + signs[j][1]) + ", " + (indices[i][2] + "" + signs[j][2]) + ", " +  signs[j][3]);
                //        z++;
                //    }
                //}
                //asdf = _ur.RuntimeState;

                if (IsConnected && _liveMoveTCP && _tcpTransform && _previousHandlePosition != _tcpHandleT.position)
                {
                    _liveMoveTCP_Timer += Time.deltaTime;
                    if (_liveMoveTCP_Timer >= 1f)
                    {
                        _previousHandlePosition = _tcpHandleT.position;
                        MoveTCPToHandleIgnoreRot();
                        _liveMoveTCP_Timer = 0f;
                    }
                }
            }
            else
            {
                _noConnectionLogTimer += Time.deltaTime;
                if (_noConnectionLogTimer >= 2f)
                {
                    Debug.LogWarning("[UrDriver] _ur is null (no UR connection) - joint angles will stay at 0.");
                    _noConnectionLogTimer = 0f;
                }
            }
        }
        private float _noConnectionLogTimer;
        private Vector3 _previousHandlePosition;

        private Quaternion URRotationToQuaternion(float rx, float ry, float rz)
        {
            var axis = new Vector3(rx, ry, rz);
            var angle = axis.magnitude;
            var axisNormal = axis.normalized;
            Quaternion q = new(
                axisNormal.x * Mathf.Sin(angle / 2),
                axisNormal.y * Mathf.Sin(angle / 2),
                axisNormal.z * Mathf.Sin(angle / 2),
                Mathf.Cos(angle * 0.5f)
            );
            return q;
        }

        public Vector3 QuaternionToURRotation(Quaternion q)
        {
            float angle = Mathf.Acos(q.w) * 2;
            Vector3 axisNormal = new(
                q.x / Mathf.Sin(angle * 0.5f),
                q.y / Mathf.Sin(angle * 0.5f),
                q.z / Mathf.Sin(angle * 0.5f)
            );

            Vector3 axis = axisNormal * angle;
            return axis;
        }

        protected override void OnApplicationQuit()
        {
            base.OnApplicationQuit();
            _ur.Stop();
        }

        public override void StopExecution()
        {
            (this as IArmDriver).Stop();
        }

        void IArmDriver.Continue()
        {
            throw new NotImplementedException();
        }

        void IArmDriver.JogCartesian(Vector3 linearVelocity, Vector3 angularVelocity, float accelerationLinear, float accelerationAngular)
        {
            throw new NotImplementedException();
        }

        void IArmDriver.JogCartesianTarget(Vector3 targetPosition, Vector3 targetRotation, float linearVelocity, float angularVelocity, float accelerationLinear, float accelerationAngular)
        {
            throw new NotImplementedException();
        }

        void IArmDriver.JogJoints(float[] angularVelocities, float angularAcceleration)
        {
            throw new NotImplementedException();
        }

        void IArmDriver.JogJointsTarget(float[] targetAngles, float angularVelocity, float angularAcceleration)
        {
            throw new NotImplementedException();
        }

        void IArmDriver.MoveCartesian(Vector3 position, Vector3 rotation, float linearVelocity, float angularVelocity, float accelerationLinear, float accelerationAngular, bool moveL)
        {
            if (!IsConnected)
                return;
            //Quaternion rot = URRotationToQuaternion(tcpArray[3], tcpArray[4], tcpArray[5]);
            //Quaternion rotUnity = new Quaternion(rot.x, -rot.y, -rot.z, rot.w);
            // Quaternion rotUnity = new Quaternion(-rot.y, -rot.z, rot.x, rot.w);
            //var tcpPos = new Vector3(tcpArray[1], tcpArray[2], -tcpArray[0]);
            //arm._tcpTransformation = new Transformation(tcpPos, rotUnity.eulerAngles);
            //new Vector3(tcpArray[1], tcpArray[2], -tcpArray[0]);
            var urPos = new Vector3(-position[2], position[0], position[1]);

            var unityRot = Quaternion.Euler(rotation);
            //new Quaternion(-rot.y, -rot.z, rot.x, rot.w);
            var urRot = QuaternionToURRotation(new Quaternion(unityRot.z, -unityRot.x, -unityRot.y, unityRot.w));

            _ur.MoveL_BaseSpace(
                urPos.x, urPos.y, urPos.z,
                urRot.x, urRot.y, urRot.z,
                linearVelocity, accelerationLinear);
            _ur.WaitForProgramDone();
        }

        float[] IArmDriver.GetInverseKinematics(Vector3 position, Vector3 rotation) => null;

        void IArmDriver.MoveJoints(float[] angles, float angularVelocity, float angularAcceleration)
        {
            if (!IsConnected)
                return;

            for (int i = 0; i < angles.Length; i++)
            {
                angles[i] = angles[i] * Mathf.Deg2Rad;
            }
            _ur.MoveTcpInJointCoord(angles[0],
                                    angles[1],
                                    angles[2],
                                    angles[3],
                                    angles[4],
                                    angles[5],
                                    angularAcceleration,
                                    angularVelocity);
            _ur.WaitForProgramDone();

        }

        void IArmDriver.Pause()
        {
            throw new NotImplementedException();
        }

        void IArmDriver.PlayProgram(string programName)
        {
            // bool finished = false;
            // _ur.RunUrProgram(programName,
            // delegate (bool s, string r)
            // {
            //     if (s)
            //     {
            //         Debug.Log($"UR program {programName} finished. {r}");
            //     }
            //     else
            //     {
            //         Debug.LogError($"UR program {programName} problem. {r}");
            //     }

            //     finished = true;
            // });

            // while (!finished)
            // {
            //     if (ProgramController.Paused())
            //     {
            //         _ur.PauseProgram(true);
            //         while (ProgramController.Paused())
            //         {
            //             Thread.Sleep(50);
            //         }
            //         _ur.PauseProgram(false);
            //     }
            //     Thread.Sleep(50);
            // }
        }

        void IArmDriver.Reset()
        {
            throw new NotImplementedException();
        }

        void IArmDriver.Stop()
        {
            _ur.StopURProgram();
            _ur.StopMoving();
        }

        public void ResetErrors()
        {
            _ur.UnlockProtectiveStop();
            // Optionally clear other errors via dashboard
        }

        public void ProgramRun()
        {
            if (!IsConnected) return;
            // Run the currently loaded program (starts it)
            _ur.PlayLoadedProgram();
        }

        public void ProgramPause()
        {
            if (!IsConnected) return;
            _ur.PauseURProgram();
        }

        public void ProgramStop()
        {
            if (!IsConnected) return;
            _ur.StopURProgram();
            _ur.StopMoving();
        }
    }
}