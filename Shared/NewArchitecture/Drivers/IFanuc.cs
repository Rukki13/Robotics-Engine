using UnityEngine;

public class IFanuc : Driver, IArmDriver
{
    string[] IArmDriver.programNames => throw new System.NotImplementedException();

    void IArmDriver.Continue()
    {
        throw new System.NotImplementedException();
    }

    void IArmDriver.JogCartesian(Vector3 linearVelocity, Vector3 angularVelocity, float accelerationLinear, float accelerationAngular)
    {
        throw new System.NotImplementedException();
    }

    void IArmDriver.JogCartesianTarget(Vector3 targetPosition, Vector3 targetRotation, float linearVelocity, float angularVelocity, float accelerationLinear, float accelerationAngular)
    {
        throw new System.NotImplementedException();
    }

    void IArmDriver.JogJoints(float[] angularVelocities, float angularAcceleration)
    {
        throw new System.NotImplementedException();
    }

    void IArmDriver.JogJointsTarget(float[] targetAngles, float angularVelocity, float angularAcceleration)
    {
        throw new System.NotImplementedException();
    }

    void IArmDriver.MoveCartesian(Vector3 position, Vector3 rotation, float linearVelocity, float angularVelocity, float accelerationLinear, float accelerationAngular)
    {
        throw new System.NotImplementedException();
    }

    void IArmDriver.MoveJoints(float[] angles, float angularVelocity, float angularAcceleration)
    {
        throw new System.NotImplementedException();
    }

    void IArmDriver.Pause()
    {
        throw new System.NotImplementedException();
    }

    void IArmDriver.PlayProgram(string programName)
    {
        throw new System.NotImplementedException();
    }

    void IArmDriver.Reset() {
        throw new System.NotImplementedException();
    }

    void IArmDriver.Stop()
    {
        throw new System.NotImplementedException();
    }
}
