using System.Threading.Tasks;
using UnityEngine;

public class NeuraDriver : Driver, IArmDriver
{
    [Configurable]
    public ArmDevice arm;

    private NeuraPythonApiCaller _neura;

    string[] IArmDriver.programNames => throw new System.NotImplementedException();

    public override void Initialize()
    {
        base.Initialize();
        if (ownership == Ownership.Local)
        {
            Debug.Log("Starting Neura Driver");
            _neura = new NeuraPythonApiCaller();
            StartCoroutine(_neura.StartGetJoints((j) =>
            {
                if (j.Count >= 6)
                {
                    for (int i = 0; i < 6; i++)
                    {
                        arm._jointAngles[i] = j[i];
                    }
                }
            }));
        }
    }

    protected override void Update()
    {
        base.Update();
        if (ownership == Ownership.Local)
        {
        }
    }

    protected override void OnApplicationQuit()
    {
        base.OnApplicationQuit();
        if (ownership == Ownership.Local)
        {
            _neura.StopNeuraPythonApiCaller();
        }
    }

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
        //Task t = _neura.RunProgramAsync(programName);
        //t.Wait();

        // TODO: Remove this after EKODA and replace with commented out lines above.
        if (programName != "AnalyzeMairaScan")
        {
            Task t = _neura.RunProgramAsync(programName);
            t.Wait();
        }
        else
        {
            Task t = _neura.CallSpecialScript();
            t.Wait();
        }
    }

    void IArmDriver.Reset()
    {
        throw new System.NotImplementedException();
    }

    void IArmDriver.Stop()
    {
        throw new System.NotImplementedException();
    }
}
