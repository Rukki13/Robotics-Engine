using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading;
using TruOS.Features.TransformationSpaces;
using TruOS.Shared;
using UnityEngine;
using URModule;

public class UrDriver : Driver, IArmDriver, IDIODriver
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

    string[] IArmDriver.programNames => _ur.URPrograms.ToArray();

    bool[] IDIODriver.inputs => inputs;
    public UrControl UrControl => _ur;
    bool[] IDIODriver.outputs => outputs;

    private UrControl _ur;

    // standard: 0-7, configurable: 8-15, tool: 16,17
    private bool[] inputs = new bool[18];
    private bool[] outputs = new bool[18];

    public bool IsConnected => _ur != null && _ur.isConnected;

    [SerializeField] private TransformationSpace _transformationSpace;
    public TransformationSpace TransformationSpace => _transformationSpace;
    [SerializeField] private Transform _tcpTransform;

    public Vector3 TCPPosition { get; private set; }
    public Vector3 TCPRotation { get; private set; }
    [SerializeField] private bool _liveMoveTCP;
    private float _liveMoveTCP_Timer;

    void Start()
    {
        Initialize();
    }

    public override void Initialize()
    {
        IPAddress ip = IPAddress.Parse(_urIp);
        _ur = new(ip, true, true, false, false);
        _ur.Start();
    }

    [SerializeField] private Transform _tcpHandleT;
    [UnityEngine.ContextMenu("Move TCP To Handle GameObject")]
    private void MoveTCPToHandleGameObject()
    {
        Vector3 pos = _transformationSpace.InverseTransformPoint(_tcpHandleT.position);
        Vector3 rot = TCPRotation;
        _ur.MoveL_BaseSpace(pos.x, pos.y, pos.z, rot.x, rot.y, rot.z, 0.1f, 0.1f);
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

            for (int i = 0; i < 6; i++)
            {
                arm._jointAngles[i] = (float)_ur.JointState[i] * Mathf.Rad2Deg;
            }
            var tcpArray = _ur.TcpPose.Select(val => (float)val).ToArray();
            //Quaternion rot = URRotationToQuaternion(tcpArray[Mathf.Abs(asdfasdf.x)] * Mathf.Sign(asdfasdf.x), tcpArray[Mathf.Abs(asdfasdf.y)] * Mathf.Sign(asdfasdf.y), tcpArray[Mathf.Abs(asdfasdf.z)] * Mathf.Sign(asdfasdf.z));

            TCPRotation = new Vector3(tcpArray[3], tcpArray[4], tcpArray[5]);
            var rot = URRotationToQuaternion(TCPRotation.x, TCPRotation.y, TCPRotation.z);
            TCPPosition = new Vector3(tcpArray[0], tcpArray[1], tcpArray[2]);
            if (_tcpTransform)
                _tcpTransform.position = _transformationSpace.TransformPoint(TCPPosition);

            //Quaternion rotUnity = new Quaternion(rot.x, -rot.y, -rot.z, rot.w);
            Quaternion rotUnity = new(-rot.y, -rot.z, rot.x, rot.w);
            arm._tcpTransformation = new Transformation(TCPPosition, rotUnity.eulerAngles);

            var urPos = new Vector3(-TCPPosition[2], TCPPosition[0], TCPPosition[1]);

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
                    MoveTCPToHandleGameObject();
                    _liveMoveTCP_Timer = 0f;
                }
            }
        }
    }
    private Vector3 _previousHandlePosition;

    public Transform[] asdfasdfasdf;
    public Vector3Int asdfasdf;

    private Quaternion URRotationToQuaternion(float rx, float ry, float rz)
    {
        var axis = new Vector3(rx, ry, rz);
        var angle = axis.magnitude;
        var axisNormal = axis.normalized;
        Quaternion q = Quaternion.identity;
        q.x = axisNormal.x * Mathf.Sin(angle / 2);
        q.y = axisNormal.y * Mathf.Sin(angle / 2);
        q.z = axisNormal.z * Mathf.Sin(angle / 2);
        q.w = Mathf.Cos(angle / 2);

        return q;

    }

    private Vector3 QuaternionToURRotation(Quaternion q)
    {
        Vector3 axisNormal = new Vector3();
        float angle = Mathf.Acos(q.w) * 2;
        axisNormal.x = q.x / Mathf.Sin(angle / 2);
        axisNormal.y = q.y / Mathf.Sin(angle / 2);
        axisNormal.z = q.z / Mathf.Sin(angle / 2);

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

    void IArmDriver.MoveCartesian(Vector3 position, Vector3 rotation, float linearVelocity, float angularVelocity, float accelerationLinear, float accelerationAngular)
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
        bool finished = false;
        _ur.RunUrProgram(programName,
        delegate (bool s, string r)
        {
            if (s)
            {
                Debug.Log($"UR program {programName} finished. {r}");
            }
            else
            {
                Debug.LogError($"UR program {programName} problem. {r}");
            }

            finished = true;
        });

        while (!finished)
        {
            if (ProgramController.Paused())
            {
                _ur.PauseProgram(true);
                while (ProgramController.Paused())
                {
                    Thread.Sleep(50);
                }
                _ur.PauseProgram(false);
            }
            Thread.Sleep(50);
        }
    }

    void IArmDriver.Reset()
    {
        throw new NotImplementedException();
    }

    void IDIODriver.SetOutput(int index, bool value)
    {
        _ur.SetDigitalOut(index, value);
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
