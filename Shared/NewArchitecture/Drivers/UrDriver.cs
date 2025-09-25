using System;
using System.Collections.Generic;
using System.Net;
using System.Threading;
using UnityEngine;
using URModule;

public class UrDriver : Driver, IArmDriver, IDIODriver
{
    [Configurable]
    public string _urIp;

    // Not sure if ArmDevice needed
    [Configurable]
    public ArmDevice arm;

    string[] IArmDriver.programNames => _ur.URPrograms.ToArray();

    bool[] IDIODriver.inputs => inputs;

    bool[] IDIODriver.outputs => outputs;

    private UrControl _ur;

    // standard: 0-7, configurable: 8-15, tool: 16,17
    private bool[] inputs = new bool[18];
    private bool[] outputs = new bool[18];


#if EKODAUI
    // This is the same crime against programming as in the NeuraDriver. Please remove ASAP.
    // Bulshit Start
    private RobotViz _urViz = null;
    float[] lastJoints = { 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f };
    float maxDiff = 1f;
    DateTime lastUpdateTime;

    private void SearchUrVizObject()
    {
        RobotViz[] vizs = FindObjectsByType<RobotViz>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);

        foreach (RobotViz rv in vizs)
        {
            if (rv.Robot == "UR20")
            {
                _urViz = rv;
                Debug.Log($"FOUND UR20!");
                lastUpdateTime = DateTime.Now;
            }
        }
    }
    // Bulshit End
#endif

    public override void Initialize()
    {
        base.Initialize();
        if (ownership == Ownership.Local)
        {
            IPAddress ip = IPAddress.Parse(_urIp);
            _ur = new(ip, true, true, false, false);
            _ur.Start();
        }
#if EKODAUI
        else
        {
            SearchUrVizObject();
        }
#endif
    }

    protected override void Update()
    {
        base.Update();
        if (ownership == Ownership.Local)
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
                    arm._jointAngles[i] = (float)_ur.JointState[i];
                }
            }
        }
#if EKODAUI
        else
        {
            if (_urViz != null)
            {
                List<float> joints = new();
                float diffSum = 0.0f;
                for (int i = 0; i < 6; i++)
                {
                    joints.Add(arm._jointAngles[i] * Mathf.Rad2Deg);
                    diffSum += Mathf.Abs(joints[i] - lastJoints[i]);
                }

                if (diffSum > maxDiff)
                {
                    _urViz.UpdateAngles(joints.ToArray(), (float)(DateTime.Now - lastUpdateTime).TotalSeconds);
                    lastUpdateTime = DateTime.Now;
                    Debug.Log($"Updated UR20!");
                }
                lastJoints = joints.ToArray();
            }
        }
#endif
    }

    protected override void OnApplicationQuit()
    {
        base.OnApplicationQuit();
        if (ownership == Ownership.Local)
        {
            _ur.Stop();
        }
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
        throw new NotImplementedException();
    }

    void IArmDriver.MoveJoints(float[] angles, float angularVelocity, float angularAcceleration)
    {
        _ur.MoveTcpInJointCoord(angles[0],
                                angles[1],
                                angles[2],
                                angles[3],
                                angles[4],
                                angles[5],
                                angularAcceleration,
                                angularVelocity);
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
}
