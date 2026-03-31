using System;
using UnityEngine;
using URModule;

public class FairinoDriver : Driver, IArmDriver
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

    string[] IArmDriver.programNames => throw new NotImplementedException();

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
        throw new NotImplementedException();
    }

    void IArmDriver.Pause()
    {
        throw new NotImplementedException();
    }

    void IArmDriver.PlayProgram(string programName)
    {
        throw new NotImplementedException();
    }

    void IArmDriver.Reset()
    {
        throw new NotImplementedException();
    }

    void IArmDriver.Stop()
    {
        throw new NotImplementedException();
    }
}
