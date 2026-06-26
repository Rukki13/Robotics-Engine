using UnityEngine;

public interface IArmDriver
{
    public Vector3 TcpPosition { get; }
    public Vector3 TcpEuler { get; }
    public float[] Angles { get; }

    public void JogJoints(float[] angularVelocities, float angularAcceleration);
    public void JogCartesian(Vector3 linearVelocity, Vector3 angularVelocity, float accelerationLinear, float accelerationAngular);

    public void JogJointsTarget(float[] targetAngles, float angularVelocity, float angularAcceleration);
    public void JogCartesianTarget(Vector3 targetPosition, Vector3 targetRotation, float linearVelocity, float angularVelocity, float accelerationLinear, float accelerationAngular);

    public void MoveJoints(float[] angles, float angularVelocity, float angularAcceleration);
    public void MoveCartesian(Vector3 position, Vector3 rotation, float linearVelocity, float angularVelocity, float accelerationLinear, float accelerationAngular, bool moveL);

    /// <summary>
    /// Joint solution (degrees, 6 axes) for an absolute base-frame pose — position in mm, rotation in
    /// the driver's RPY (deg) convention. Returns null if the arm can't solve it / doesn't support IK.
    /// </summary>
    public float[] GetInverseKinematics(Vector3 position, Vector3 rotation);

    public void PlayProgram(string programName);
    public void Pause();
    public void Continue();
    public void Stop();
    public void Reset();
}