
using UnityEngine;
using Unity.Robotics.ROSTCPConnector;
using RosMessageTypes;
public class TestPublisher : MonoBehaviour {
    ROSConnection ros;

    // The game object
    public GameObject cube;
    // Publish the cube's position and rotation every N seconds
    public float publishMessageFrequency = 0.1f;

    // Used to determine how much time has elapsed since the last message was published
    private float timeElapsed;

    void Start() {
        
        // start the ROS connection
        ros = ROSConnection.GetOrCreateInstance();
        ros.RegisterPublisher<RosMessageTypes.Std.Float64Msg>("left_rpm");
        ros.RegisterPublisher<RosMessageTypes.Std.Float64Msg>("right_rpm");
    }

    private void Update() {
        timeElapsed += Time.deltaTime;

        if (timeElapsed > publishMessageFrequency) {
            
            // Finally send the message to server_endpoint.py running in ROS
            ros.Publish("left_rpm", new RosMessageTypes.Std.Float64Msg(-AgvInterface.main.differentialDrive.actualVelL));
            ros.Publish("right_rpm", new RosMessageTypes.Std.Float64Msg(AgvInterface.main.differentialDrive.actualVelR));

            timeElapsed = 0;
        }
    }
}
