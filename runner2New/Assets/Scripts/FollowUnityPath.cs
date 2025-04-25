using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class FollowUnityPath : MonoBehaviour {

    public GameObject bodyRealRobot;

    public static FollowUnityPath main;

    private void Awake() {
        main = this;
    }

    public void SetParamters(Vector4 t_footprint, Vector2 t_sizeRobot) {


        footPrint = t_footprint;
        footPrintInConfigFile = t_footprint;
        currentSizeRobot = t_sizeRobot;

        bodyRealRobot.transform.localScale = new Vector3(currentSizeRobot.x, bodyRealRobot.transform.localScale.y, currentSizeRobot.y);
       
    }



    public List<Vector2> GetLaserData() {
        return AgvInterface.main.sensorFront.worldPoints.Concat(AgvInterface.main.sensorBack.worldPoints).ToList();
    }



  
    public Vector4 footPrint { private set; get; } = new Vector4(0.4f, 0.2f, 0.2f, 0.2f);
    private Vector4 footPrintInConfigFile = new Vector4(0.4f, 0.2f, 0.2f, 0.2f);
    // paramters
    public Vector2 currentSizeRobot { private set; get; } = new Vector2();


    public void ChangeSafetyFiled(bool _on_frontLaser, bool _on_backLaser) {
        //DriveConnection.main.SwitchSafetyFieldSets(_on_frontLaser ? 1 : 0, _on_backLaser ? 1 : 0);
        AgvInterface.main.setSafetyState(_on_frontLaser ? SafetyState.Wide : SafetyState.Narrow);

        if (_on_frontLaser)
            footPrint = footPrintInConfigFile;
        if (!_on_frontLaser)
            footPrint = new Vector4(0.0f, 0.0f, 0.0f, 0.0f);
    }

    public void SetSizeFootPrint(Vector4 t_newfootprint, Vector2 t_newsizeRobot) {
        footPrint = t_newfootprint;
        currentSizeRobot = t_newsizeRobot;
    }
}
