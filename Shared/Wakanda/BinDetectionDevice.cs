#if ROBOT
using RosSharp.RosBridgeClient.MessageTypes.Baeum;
#endif
using System.Threading;
using UnityEngine;

public class BinDetectionDevice : RobotDevice
{
    [Configurable]
    public RosDevice ros;

    public static Vector3 Ros2Unity(Vector3 vector3)
    {
        return new Vector3(vector3.y, vector3.z, -vector3.x);
    }
    [ExportFunction("Detect")]
    public bool Detect([ExportParameter("result", variableType = typeof(Transformation))] ProgramVariableReference result)
    {
#if ROBOT
        Debug.Log("sfdgsdfg1");
        BinDetectionResponse response = null;
        ros.CallService<BinDetectionRequest, BinDetectionResponse>("/bin_detection", new BinDetectionRequest(), delegate (BinDetectionResponse _response)
        {
            Debug.Log("sfdgsdfg2");
            response = _response;
        });
        while (response == null)
        {
            Thread.Sleep(100);
        }
        Debug.Log("sfdgsdfg3");

        Debug.Log($"{response.success} -- {new Vector3((float)response.position.x, (float)response.position.y, (float)response.position.z)} -- {new Vector3((float)response.rpy_orientation.x * 0, (float)response.rpy_orientation.y * 0, -(float)response.rpy_orientation.z)}");
        var transformation = new Transformation(
            Ros2Unity(new Vector3((float)response.position.x, (float)response.position.y, (float)response.position.z)),
            Ros2Unity(new Vector3((float)response.rpy_orientation.x * 0, (float)response.rpy_orientation.y * 0, -(float)response.rpy_orientation.z) * Mathf.Rad2Deg)
            //Vector3.zero
            );
        Debug.Log(transformation);
        result.SetValue(transformation);
        //
        return response.success;

#else
return false;
#endif

    }
}
