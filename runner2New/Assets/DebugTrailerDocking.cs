using Navigation;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[ExecuteInEditMode]
public class DebugTrailerDocking : MonoBehaviour
{
    public Transform trailer;
    public Transform agv;

    // Start is called before the first frame update
    void Start()
    {
        
    }

    public Transform pathPointDebug;


    public float targetSteeringAngle;
    public float steeringError;
    public float smoothedAngleError;


    public float debugLinearSpeeedFactor;
    public Navigation.NavigationPath.PathPoint pathPoint;


    public float crossTrackErrorStrength;
    public float steeringStrength;


    public float angleError;
    // Update is called once per frame
    void Update() {

        trailer.position = (trailer.transform.position - agv.position).normalized * 1.3f + agv.position;
        trailer.forward = (agv.position - trailer.transform.position).normalized;
        //pathPoint = new NavigationPath.PathPoint();
        //pathPoint.pos = pathPointDebug.position.AsVector2();
        //pathPoint.dir = pathPointDebug.forward.AsVector2();
        //Vector2 trailerDirection = trailer.transform.forward.AsVector2();
        //Vector2 trailerPosition = trailer.transform.position.AsVector2();
        //var speed = TrailerMove(crossTrackErrorStrength, steeringStrength, pathPoint, trailerPosition, trailerDirection, agv.forward.AsVector2());
        //if (Application.isPlaying) {
        //    agv.transform.position += -agv.transform.forward * speed.x * Time.deltaTime * 5;
        //    agv.transform.rotation = Quaternion.Euler(agv.transform.rotation.eulerAngles + new Vector3(0, speed.y * Time.deltaTime * 5 * Mathf.Rad2Deg, 0)); ;
        //}
    }


    public static Vector2 TrailerMove(float crossTrackErrorStrength, float steeringStrength, Navigation.NavigationPath.PathPoint pathPoint, Vector2 trailerPosition, Vector2 trailerDirection, Vector2 agvForward) {




        float bSign = -1;

        Vector2 tangent = new Vector2(-pathPoint.dir.y, pathPoint.dir.x);

        float crossTrackError = Vector2.Dot(tangent, trailerPosition - pathPoint.pos);
        float correctionAngle = Mathf.Atan(-crossTrackError * crossTrackErrorStrength) * Mathf.Rad2Deg;
        float angleError = Vector2.SignedAngle(bSign * trailerDirection, pathPoint.dir) + correctionAngle;

        float pathSteer = Mathf.Atan(pathPoint.anglesPerMeter * Mathf.Deg2Rad) * Mathf.Rad2Deg;

        float targetSteeringAngle =  - Mathf.Clamp(pathSteer + angleError * steeringStrength, -90, 90);
        float currentSteeringAngle = Vector2.SignedAngle(trailerDirection, agvForward);
        float steeringError = currentSteeringAngle - targetSteeringAngle;

        //

        float angularSpeed = Mathf.Clamp(steeringError * 0.03f, -0.1f, 0.1f);
        float linearSpeed = 0.1f - Mathf.Abs(Mathf.Clamp(steeringError * 0.003f, -0.1f, 0.1f));

        NavigationDebug.DrawLine(trailerPosition, trailerPosition + trailerDirection, Color.gray);

        NavigationDebug.DrawLine(pathPoint.pos, pathPoint.pos + tangent * crossTrackError, Color.red);
        NavigationDebug.DrawLine(pathPoint.pos, pathPoint.pos + (Vector2)(Quaternion.Euler(0, 0, correctionAngle) * pathPoint.dir), Color.green);
        NavigationDebug.DrawLine(pathPoint.pos, pathPoint.pos - agvForward, Color.yellow);
        NavigationDebug.DrawLine(pathPoint.pos, pathPoint.pos + pathPoint.dir, Color.blue);

        return new Vector2(linearSpeed, angularSpeed);
    }

}
