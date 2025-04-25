using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class UrController : MonoBehaviour
{

    private static UrController _main;
    public static UrController main {
        get {
            if (_main == null) {
                _main = FindObjectOfType<UrController>();
            }
            return _main;
        }
    }
    public Transform robotCoordinateSystem;

    public float accelleration;
    public float velocity;

    public Transform testTransform;
    public bool test;
    public bool testMove;
    public bool testPickup;
    public bool testPlace;
    private void Update() {
       // if (test) {
       //     test = false;
       //     StartCoroutine(CorretctTile(testTransform.position, testTransform.rotation.eulerAngles.y, Vector3.up));
       // }

        if (testMove) {
            testMove = false;
            StartCoroutine(MoveTcpToPoint(new UrPathPoint(testTransform)));
        }

        if (testPickup) {
            testPickup = false;
            StartCoroutine(MoveTcpToPoint(new UrPathPoint(testTransform)));
            StartCoroutine(PickupTile(Vector3.up));
        }

        if (testPlace) {
            testPlace = false;
            StartCoroutine(MoveTcpToPoint(new UrPathPoint(testTransform)));
            StartCoroutine(PlaceTile(Vector3.up));
        }
    }

    private void Start() {
    }


    public IEnumerator MoveTcpToPoint(UrPathPoint point, CoordinateSpace coordinateSpace = CoordinateSpace.Global, float t_velocity = -1) {

        if (t_velocity < 0)
            t_velocity = velocity;
        string cmd = $"movel({point.Stringfy(coordinateSpace)}, a = {accelleration}, v = {t_velocity})";
       

        yield return URDashboardConnector.main.RunScript(cmd, "MoveTcpToPoint", success => Debug.Log("Play Program was " + (success ? "success" : "fail")));

    }
    public string MoveTcp(UrPathPoint point) {

       return $"movel({point.Stringfy()}, a = {accelleration}, v = {velocity})";


    }



    public IEnumerator MoveTcpOnPath(List<UrPathPoint> points, float blend, CoordinateSpace coordinateSpace = CoordinateSpace.Global, float t_velocity = -1) {
        if (t_velocity < 0)
            t_velocity = velocity;
        string cmd = "";
        for (int i = 0; i < points.Count; i++) {
            float maxBlend = Mathf.Max(Mathf.Min((points[Mathf.Max(i - 1, 0)].pos - points[i].pos).magnitude, (points[Mathf.Min(i + 1, points.Count - 1)].pos - points[i].pos).magnitude) - blend, 0);
            cmd += $"movel({points[i].Stringfy(coordinateSpace)}, a={accelleration}, v={t_velocity}, r={Mathf.Min(blend, maxBlend)})\n";
        }

        yield return URDashboardConnector.main.RunScript(cmd, "MoveTcpOnPath");
    }
    private Vector3 QuaternionToURRotation(Quaternion q) {
        Vector3 axisNormal = new Vector3();
        float angle = Mathf.Acos(q.w) * 2;
        axisNormal.x = q.x / Mathf.Sin(angle / 2);
        axisNormal.y = q.y / Mathf.Sin(angle / 2);
        axisNormal.z = q.z / Mathf.Sin(angle / 2);

        Vector3 axis = axisNormal * angle;
        return axis;

    }
    public IEnumerator PickupTile(Vector3 normal) {
        velocity = 0.02f;
        string cmd = @$"
{WaitTcpSteady()}
{ZeroForces()}
{SetVaccuumStatus(true)}
{MoveWithForce(-normal, 20)}
{FlexPressTile(-normal, 20, 1)}

force_mode_set_damping(1)
force_mode(get_actual_tcp_pose(), [1,1,1,1,1,1], [0,0,0,0,0,0], 2, [{0.01f}, {0.01f}, {0.01f}, {0.1f}, {0.1f}, {0.1f}])
sleep(1)
end_force_mode()
#movel(pose_trans(get_actual_tcp_pose(), p[0, 0, -0.005, 0, 0, 0]), a={accelleration}, v={velocity})
";
        velocity = 0.5f;

        yield return URDashboardConnector.main.RunScript(cmd, "Force-Mode", success => Debug.Log("Play Program was " + (success ? "success" : "fail")));
    }

    public IEnumerator PlaceTile(Vector3 normal) {
        velocity = 0.02f;
        string cmd = @$"
{ZeroForces()}
{MoveWithForce(-normal, 20)}
{FlexPressTile(-normal, 20, 2)}
{ReleaseTile()}
movel(pose_trans(get_actual_tcp_pose(), p[0, 0, -0.005, 0, 0, 0]), a={accelleration}, v={velocity})
";
        velocity = 0.5f;

        yield return URDashboardConnector.main.RunScript(cmd, "Force-Mode", success => Debug.Log("Play Program was " + (success ? "success" : "fail")));
    }

    public IEnumerator SetVaccuum(bool engaged) {
        string cmd = @$"
{SetVaccuumStatus(engaged)}
";

        yield return URDashboardConnector.main.RunScript(cmd, "Force-Mode", success => Debug.Log("Play Program was " + (success ? "success" : "fail")));
    }

//    public IEnumerator CorretctTile(Vector2 relativePos, float relativeRot, Vector3 normal) {
//        velocity = 0.02f;
//
//        Vector3 unityRelPos = robotCoordinateSystem.InverseTransformDirection(relativePos.AsVector3());
//        Vector3 robotRelPos = new Vector3(-unityRelPos.x, unityRelPos.y, unityRelPos.z);
//      
//
//
//        UrPathPoint point = new UrPathPoint(URRobotManager.main.tcpPositionCoordinateSystem.position, FindObjectOfType<NewErrorDetection>().tileBufferCoordinateSystem.rotation);
//        point.pos.y += 0.05f;
//
//        string cmd = @$"
//#{MoveTcp(point)}
//{WaitTcpSteady()}
//{ZeroForces()}
//{SetVaccuumStatus(true)}
//{MoveWithForce(-normal, 20)}
//{FlexPressTile(-normal, 40, 1)}
//
//force_mode_set_damping(1)
//force_mode(get_actual_tcp_pose(), [1,1,1,1,1,1], [0,0,0,0,0,0], 2, [{0.01f}, {0.01f}, {0.01f}, {0.1f}, {0.1f}, {0.1f}])
//sleep(1)
//end_force_mode()
//movel(pose_trans(get_actual_tcp_pose(), p[0, 0, -0.001, 0, 0, 0]), a={accelleration}, v={velocity})
//
//movel(pose_add(pose_trans(get_actual_tcp_pose(), p[0, 0, 0, 0,0,{Mathf.Deg2Rad * relativeRot}]),p[{robotRelPos.x}, {robotRelPos.y}, {robotRelPos.z}, 0,0,0]), a={accelleration}, v={0.005})
//
//#originalPose = get_actual_tcp_pose()
//#movel(pose_trans(originalPose, p[0, -0.0005, 0, 0, 0, 0.00436332312]), a={accelleration}, v={0.02})
//#movel(pose_trans(originalPose, p[0, 0.0005, 0, 0, 0, -0.00436332312]), a={accelleration}, v={0.02})
//#movel(originalPose, a={accelleration}, v={0.02})
//#
//#movel(pose_trans(originalPose, p[0.0005, 0, 0, 0, 0, 0.00436332312]), a={accelleration}, v={0.02})
//#movel(pose_trans(originalPose, p[-0.0005, 0, 0, 0, 0, -0.00436332312]), a={accelleration}, v={0.02})
//#movel(originalPose, a={accelleration}, v={0.02})
//#
//#movel(pose_trans(originalPose, p[0, 0, 0, 0, 0, 0.00436332312]), a={accelleration}, v={0.02})
//#movel(pose_trans(originalPose, p[0, 0, 0, 0, 0, -0.00436332312]), a={accelleration}, v={0.02})
//#movel(pose_trans(originalPose, p[0, 0, 0, 0, 0, 0.0065449846]), a={accelleration}, v={0.02})
//#movel(originalPose, a={accelleration}, v={0.02})
//sleep(0.5)
//
//{MoveWithForce(-normal, 20)}
//{FlexPressTile(-normal, 80, 2)}
//
//{ReleaseTile()}
//
//movel(pose_trans(get_actual_tcp_pose(), p[0, 0, -0.005, 0, 0, 0]), a={accelleration}, v={velocity})
//";
//        velocity = 0.5f;
//
//        yield return URDashboardConnector.main.RunScript(cmd, "Force-Mode", success => Debug.Log("Play Program was " + (success ? "success" : "fail")));
//    }


    public IEnumerator ChangeValveStatus(bool engaged)
    {
        string t = "True";
        string f = "False";
        string cmd = $@"

################################### Set Vaccuum Status ###################################
set_standard_digital_out(2,{(engaged ? f : t)})
set_standard_digital_out(3,{(engaged ? t : f)})

";
        yield return URDashboardConnector.main.RunScript(cmd, "ChangeValveStatus", success => Debug.Log("Play Program was " + (success ? "success" : "fail")));

    }
    public bool vaccuumStatus;
    public string SetVaccuumStatus(bool engaged) {
        vaccuumStatus = engaged;
        string t = "True";
        string f = "False";
        // set_tool_digital_out(0,{ (engaged ? f : t)})
        return $@"

################################### Set Vaccuum Status ###################################

set_digital_out(4,{(engaged ? t : f)})

";
    }
    public string WaitTcpSteady() {
        return $@"

################################### Wait Tcp Steady ###################################
while not(is_steady()):
    sleep(0.15)
end
sleep(0.5)

";
    }

    public string MoveWithForce(Vector3 direction, float force, float duration = 0) {
        Vector3 moveVector = UrController.main.robotCoordinateSystem.InverseTransformDirection(direction).normalized * velocity;

        return $@"
################################### Move With Force ###################################
startForce = force()
timer = 0.0
while ((timer < {duration}) or (force() -startForce < {force})): 
    pd = 1 - ((force() -startForce) / {force})
    if (pd > 1):
        pd = 1
    end

    if (pd < 0.001):
        pd = 0.0
        timer = timer + 0.001
        #stopl({accelleration})
    else:
        timer = 0
    end
    speedl([{-moveVector.x} * pd, {moveVector.y} * pd, {moveVector.z} * pd, 0, 0, 0], a={accelleration}, t = 0.001)
end
";
    }


    public string FlexPressTile(Vector3 direction, float force, float duration) {
        Vector3 moveVector = UrController.main.robotCoordinateSystem.InverseTransformDirection(direction).normalized * velocity;
        return @$"
################################### Flex Press Tile ###################################
force_mode_set_damping(1)
startForce = force()
timer = 0.0
force_mode(get_actual_tcp_pose(), [1,1,0,1,1,0], [0,0,{force},0,0,0], 2, [{0.01f}, {0.01f}, 1, {0.1f}, {0.1f}, 1])
#force_mode(get_actual_tcp_pose(), [0,0,0,1,1,0], [0,0,{force},0,0,0], 2, [1,1, 1, {0.1f}, {0.1f}, 1])

while ((timer < {duration})): 
    pd = 1 - ((force() -startForce) / {force})
    if (pd > 1):
        pd = 1
    end

    if (pd < 0.001):
        pd = 0.0
        #stopl({accelleration})
    else:
        
    end
    speedl([{-moveVector.x} * pd, {moveVector.y} * pd, {moveVector.z} * pd, 0, 0, 0], a={accelleration}, t = 0.001)
    timer = timer + 0.001
end
end_force_mode()
";
    }

    private string ZeroForces() {
        return "zero_ftsensor()";
    }
    public string ReleaseTile(bool zeroForces = false) {
       
        return $@"
################################### Release Tile ###################################

force_mode_set_damping(1)
force_mode(get_actual_tcp_pose(), [1,1,1,1,1,1], [0,0,0,0,0,0], 2, [1,1,1,1,1,1])
{SetVaccuumStatus(false)}
sleep(1)

end_force_mode()

";
    }


}



