using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Navigation;
using System.Linq;

public class DockingManager : MonoBehaviour
{
    public static DockingManager main;
    private TruMarkerTransform debugMarker;
    // Start is called before the first frame update
    void Awake ()
    {
        main = this;
    }
    public IEnumerator DockRack(Vector2 stationSearchPosition, Vector3 t_offsetDocking, Mission context) {
      
        LogManager.main.PublicLogManager("Reach to entry Point of VL Marker", 3);


        var laserPose = NavigationAgent.main.state.position;
        Vector3 t_poseDocking = Vector3.zero;

        int rediscoverMarkerRetrys = 0;
        var timeWithoutFindingMarker = new System.Diagnostics.Stopwatch();



        FollowUnityPath.main.ChangeSafetyFiled(false, false);




        StationDocking stationDocking = StationDocking.main;
        stationDocking.StartNewSearch(new Vector2(0.66f, 0.7f), new Vector2(0.35f, 0.8f), new Vector2(0.55f, 0.75f));
        bool directionChosen = false;
        bool backward = false;
        bool onRails = false;
        bool rotateToRail = false;

        Navigation.NavigationHandle navigationHandle = null;

        while (true) {//!stopDocking

            laserPose = NavigationAgent.main.state.position;
            bool foundMarker;



            float searchRadius = 1.0f;
            Navigation.NavigationDebug.DrawCircle(stationSearchPosition, searchRadius, Color.cyan);


            foundMarker = stationDocking.TryFindClosestStation(AgvInterface.main.sensorFront.worldPoints, AgvInterface.main.sensorBack.worldPoints, laserPose, stationSearchPosition, searchRadius);
            var mobileStationTransform = stationDocking.currentStation;
        

            if (!foundMarker && mobileStationTransform == null) {


                if (!timeWithoutFindingMarker.IsRunning) {
                    timeWithoutFindingMarker.Start();
                }

                yield return new WaitForEndOfFrame();

                if (timeWithoutFindingMarker.ElapsedMilliseconds > 5000) {
                    timeWithoutFindingMarker.Reset();
                    timeWithoutFindingMarker.Start();
                    rediscoverMarkerRetrys++;
                    //start rotating to get better chances at scanning environment
                    Debug.Log("Start Searching");
                    AgvInterface.main.differentialDrive.SetTargetVelocity(0, 0.4f);
                    if (rediscoverMarkerRetrys >= 3) {
                        AgvInterface.main.differentialDrive.SetTargetVelocity(0, 0);
                        yield return context.WaitForErrorResolve($"Did not find marker after {rediscoverMarkerRetrys} retrys!");
                        rediscoverMarkerRetrys = 0;
                        timeWithoutFindingMarker.Reset();
                    }
                }
                continue;
            } else {
                timeWithoutFindingMarker.Reset();
            }




            Vector2 robotPos = NavigationAgent.main.state.position;

            Vector2 relativeRobotPos = new Vector2(Vector2.Dot(mobileStationTransform.right, robotPos - mobileStationTransform.backCenter),
                                                   Vector2.Dot(mobileStationTransform.forward, robotPos - mobileStationTransform.backCenter));// testVLMarker.main.vLMarkerTransform.InverseTransformPoint(realRobot.transform.position);

            Vector2 robotForward = NavigationAgent.main.state.forward;

            float angleOffset = Vector2.SignedAngle(robotForward, mobileStationTransform.forward);
            float forwardOffset = relativeRobotPos.y - t_offsetDocking.y;
            float sideOffset = relativeRobotPos.x - t_offsetDocking.x;

            if (forwardOffset < 0) {
                Debug.Log("reach to goal, alternative, " + " distZ: " + forwardOffset.ToString("F5") + " distance to side: " + sideOffset.ToString("F4"));
                break;
            }

           
            Debug.DrawRay(NavigationAgent.main.state.position.AsVector3(), NavigationAgent.main.state.forward.AsVector3(), Color.green);
            Debug.DrawRay(NavigationAgent.main.state.position.AsVector3(), NavigationAgent.main.state.forward.AsVector3(), Color.green);


            if (!onRails) {

                if (navigationHandle == null) {
                    Vector2 targetPos = mobileStationTransform.backCenter + mobileStationTransform.forward * 1;
                    Vector2 relPos = Navigation.NavigationAgent.main.state.position - (mobileStationTransform.backCenter + mobileStationTransform.forward * 1);
                    //if (Vector2.Dot(mobileStationTransform.forward, relPos) < -0.1f ||
                    //    Mathf.Abs(Vector2.Dot(mobileStationTransform.right, relPos)) > 0.1f) {
                    //    navigationHandle = Navigation.NavigationAgent.main.GoTo(targetPos, mobileStationTransform.forward, false, true, context);
                    //} else {
                    //    onRails = true;
                    //    FollowUnityPath.main.ChangeSafetyFiled(false, false);
                    //}

                        navigationHandle = Navigation.NavigationAgent.main.GoTo(targetPos, mobileStationTransform.forward, false, true, context);
                    }

                if (!onRails && navigationHandle.done) {
                    onRails = true;
                    FollowUnityPath.main.ChangeSafetyFiled(false, false);
                }
                

            } else {
                if (Mathf.Abs(angleOffset) > 10) {
                    rotateToRail = true;
                }

                if (rotateToRail) {
                    AgvInterface.main.differentialDrive.SetTargetVelocity(0, Mathf.Clamp((angleOffset) / 45, -1, 1));

                    Debug.Log("Rotate towards target angleOffset " + angleOffset);
                    if (Mathf.Abs(angleOffset) < 3) {
                        rotateToRail = false;
                        AgvInterface.main.differentialDrive.SetTargetVelocity(0, 0);
                    }
                } else {
                    float targetAngle = Mathf.Clamp(Vector2.Dot(robotPos - mobileStationTransform.backCenter, mobileStationTransform.right), -0.05f, 0.05f) * 50 * 5;
                    targetAngle = Mathf.Clamp(targetAngle, -7, 7);

                    float angularSpeed = Mathf.Clamp(targetAngle - angleOffset, -2, 2) * 0.05f;

                    
                    float linearSpeed = -0.05f - 0.15f * Mathf.Pow(Mathf.Clamp01(1 - Mathf.Abs(angleOffset / 5)), 0.5f) * Mathf.Clamp01((forwardOffset * 100) / 20);

                    AgvInterface.main.differentialDrive.SetTargetVelocity(linearSpeed, -angularSpeed);
                    
                }


            }
            yield return new WaitForEndOfFrame();
        }
        AgvInterface.main.differentialDrive.SetTargetVelocity(0,0);
        
        AgvInterface.main.differentialDrive.SetTargetVelocity(0, 0);


        //FollowUnityPath.main.PublishGoalStatus(3);

        yield return new WaitForEndOfFrame();
    }

    public NewMarkerDetection newMarkerDetection;


    public IEnumerator DockLVLMarker(MapMarker marker, Mission context) {
        yield return DockGeneralMarker(marker, "lvl", context);
    }

    public IEnumerator DockGeneralMarker(MapMarker marker, string markerName, Mission context) {

        Vector2 stationPosition = new Vector2(marker.x, marker.y);
        bool frontMarker = marker.isFrontMarker;
        Vector2 offset = marker.offsetTranslation;
        bool stopDocking = false;



        Debug.Log("Station Position is " + stationPosition);
        AgvInterface.main.setSafetyState(SafetyState.Narrow);
        TruMarkerTransform resultMarker = null;
        Matrix4x4 searchPos = Matrix4x4.TRS(new Vector3(marker.x, 0, marker.y), Quaternion.Euler(0, -marker.r, 0), Vector3.one);
        int retries = 0;
        do {
            Navigation.NavigationDebug.DrawCircle(stationPosition, 1, Color.cyan);
            var cropedLaserPoints = FollowUnityPath.main.GetLaserData().Where(val => (val - stationPosition).magnitude < 0.5f).ToList();
            for (int i = 0; i < cropedLaserPoints.Count - 1; i++) {
                Debug.DrawLine(cropedLaserPoints[i].AsVector3(), cropedLaserPoints[i + 1].AsVector3(), Color.cyan);
            }
            bool foundMarker = newMarkerDetection.DetectMarker(markerName, cropedLaserPoints, searchPos, out var marterTransform);

            if (!foundMarker) {
                retries++;
                if (retries > 30) {
                    AgvInterface.main.differentialDrive.SetTargetVelocity(0, 0.2f);
                    yield return new WaitForSeconds(1f);
                    AgvInterface.main.differentialDrive.SetTargetVelocity(0, 0);
                    retries = 0;
                }
            } else {
                resultMarker = new TruMarkerTransform(marterTransform.GetPosition().AsVector2(), (marterTransform.rotation * Vector3.forward).AsVector2());
            }
            //resultMarker = ICPLineRegistration.FindMarker(ICPLineRegistration.lvlMarker, cropedLaserPoints);
            //if (resultMarker == null) {
            //    retries++;
            //    if (retries > 30) {
            //        AgvInterface.main.differentialDrive.SetTargetVelocity(0, 0.2f);
            //        yield return new WaitForSeconds(1f);
            //        AgvInterface.main.differentialDrive.SetTargetVelocity(0, 0);
            //        retries = 0;
            //    }
            //}
            yield return new WaitForEndOfFrame();

        } while (resultMarker == null && !stopDocking);

        debugMarker = resultMarker;

        List<Vector2> t_cs = new List<Vector2>() { debugMarker.position, debugMarker.position + debugMarker.forward };
        //ICPLineRegistration.main.ShowLines(t_cs, Color.yellow, "first marker");

        List<TruMarkerTransform> markerBuffer = new List<TruMarkerTransform>();


        while (!stopDocking && markerBuffer.Count < 10) {
            yield return new WaitForEndOfFrame();
            var cropedLaserPoints = FollowUnityPath.main.GetLaserData().Where(val => (val - stationPosition).magnitude < 0.5f).ToList();

            var foundMarker = newMarkerDetection.DetectMarker(markerName, cropedLaserPoints, searchPos, out var newMarkerTransform); ;// ICPLineRegistration.FindMarker(ICPLineRegistration.lvlMarker, cropedLaserPoints, resultMarker);
            if (foundMarker) {
                markerBuffer.Add(new TruMarkerTransform(newMarkerTransform.GetPosition().AsVector2(), (newMarkerTransform.rotation * Vector3.forward).AsVector2()));

            }
        }

        resultMarker.forward = new Vector2(markerBuffer.Average(val => val.forward.x), markerBuffer.Average(val => val.forward.y)).normalized;
        resultMarker.position = new Vector2(markerBuffer.Average(val => val.position.x), markerBuffer.Average(val => val.position.y));



        if (frontMarker) {
            
            //t_cs = new List<Vector2>() { resultMarker.position, resultMarker.position + resultMarker.forward };
            //ICPLineRegistration.main.ShowLines(t_cs, Color.yellow, "10 avg");


            if (!stopDocking) {
                Debug.Log("Found Marker at " + resultMarker.position);
                var navigationHandle = Navigation.NavigationAgent.main.GoTo(resultMarker.position + marker.entryPos.x * resultMarker.right + marker.entryPos.y * resultMarker.forward, -resultMarker.forward, false, true, context);
                while (!navigationHandle.done) {
                    yield return new WaitForEndOfFrame();
                    var cropedLaserPoints = FollowUnityPath.main.GetLaserData().Where(val => (val - stationPosition).magnitude < 0.5f).ToList();
                    //var newMarker = ICPLineRegistration.FindMarker(ICPLineRegistration.lvlMarker, cropedLaserPoints, resultMarker);
                    //if (newMarker != null) {
                    //    markerBuffer.Add(newMarker);
                    //}
                    var foundMarker = newMarkerDetection.DetectMarker(markerName, cropedLaserPoints, searchPos, out var newMarkerTransform); ;// ICPLineRegistration.FindMarker(ICPLineRegistration.lvlMarker, cropedLaserPoints, resultMarker);
                    if (foundMarker) {
                        markerBuffer.Add(new TruMarkerTransform(newMarkerTransform.GetPosition().AsVector2(), (newMarkerTransform.rotation * Vector3.forward).AsVector2()));
                    }
                }
            }
            retries = 0;
            while (!stopDocking && markerBuffer.Count < 30) {
                yield return new WaitForEndOfFrame();
                var cropedLaserPoints = FollowUnityPath.main.GetLaserData().Where(val => (val - stationPosition).magnitude < 0.5f).ToList();
                //var newMarker = ICPLineRegistration.FindMarker(ICPLineRegistration.lvlMarker, cropedLaserPoints, resultMarker);

                var foundMarker = newMarkerDetection.DetectMarker(markerName, cropedLaserPoints, searchPos, out var newMarkerTransform); ;// ICPLineRegistration.FindMarker(ICPLineRegistration.lvlMarker, cropedLaserPoints, resultMarker);
                if (foundMarker) {
                    markerBuffer.Add(new TruMarkerTransform(newMarkerTransform.GetPosition().AsVector2(), (newMarkerTransform.rotation * Vector3.forward).AsVector2()));
                } else {
                    retries++;
                    if (retries > 30) {
                        AgvInterface.main.differentialDrive.SetTargetVelocity(0, 0.2f);
                        yield return new WaitForSeconds(1f);
                        AgvInterface.main.differentialDrive.SetTargetVelocity(0, 0);
                        retries = 0;
                    }
                }
            }
            //Rotate back to Premarker position
            while (!stopDocking) {
                if (Vector2.Angle(-resultMarker.forward, NavigationAgent.main.state.forward) > 5) {
                    AgvInterface.main.differentialDrive.SetTargetVelocity(0, 0.2f * Mathf.Sign(Vector2.SignedAngle(NavigationAgent.main.state.forward, -resultMarker.forward)));
                    yield return null;
                } else {
                    AgvInterface.main.differentialDrive.SetTargetVelocity(0, 0);
                    break;
                }
            }

            int count = 0;
            while (!stopDocking) {
                var cropedLaserPoints = FollowUnityPath.main.GetLaserData().Where(val => (val - stationPosition).magnitude < 0.5f).ToList();
                //var newMarker = ICPLineRegistration.FindMarker(ICPLineRegistration.lvlMarker, cropedLaserPoints, resultMarker);
                //if (newMarker != null) {
                //    markerBuffer.Add(newMarker);
                //    if (markerBuffer.Count > 50) {
                //        markerBuffer.RemoveAt(0);
                //    }
                //}
                var foundMarker = newMarkerDetection.DetectMarker(markerName, cropedLaserPoints, searchPos, out var newMarkerTransform); ;// ICPLineRegistration.FindMarker(ICPLineRegistration.lvlMarker, cropedLaserPoints, resultMarker);
                if (foundMarker) {
                    markerBuffer.Add(new TruMarkerTransform(newMarkerTransform.GetPosition().AsVector2(), (newMarkerTransform.rotation * Vector3.forward).AsVector2()));
                    if (markerBuffer.Count > 50) {
                        markerBuffer.RemoveAt(0);
                    }
                }

                resultMarker.forward = new Vector2(markerBuffer.Average(val => val.forward.x), markerBuffer.Average(val => val.forward.y)).normalized;
                resultMarker.position = new Vector2(markerBuffer.Average(val => val.position.x), markerBuffer.Average(val => val.position.y));

                searchPos = Matrix4x4.TRS(new Vector3(resultMarker.position.x, 0, resultMarker.position.y), Quaternion.Euler(0, -Vector2.SignedAngle(new Vector2(0,1),resultMarker.forward), 0), Vector3.one);
                Debug.DrawRay(resultMarker.position.AsVector3(), resultMarker.forward.AsVector3(), Color.green); ;
                /*
                t_cs = new List<Vector2>() { resultMarker.position, resultMarker.position + resultMarker.forward };
                ICPLineRegistration.main.ShowLines(t_cs, Color.yellow, "50 avg " + count);
                count++;
                */
                /* old process
                float angleOffset = Vector2.SignedAngle(Navigation.NavigationAgent.main.state.forward, resultMarker.forward);// realRobot.transform.eulerAngles.y - (testVLMarker.main.vLMarkerTransform.eulerAngles.y - 90);
                float forwardOffset = Vector2.Dot(Navigation.NavigationAgent.main.state.position - resultMarker.position, resultMarker.forward) - offset.y;
                
                float targetAngle = -Mathf.Clamp(Vector2.Dot(Navigation.NavigationAgent.main.state.position - resultMarker.position, new Vector2(-resultMarker.forward.y, resultMarker.forward.x)), -0.05f, 0.05f) * 50 * 5;
                targetAngle = Mathf.Clamp(targetAngle, -15, 15);
                float angularSpeed = Mathf.Clamp(targetAngle - angleOffset, -2, 2) * 0.05f;
                float linearSpeed = -0.05f - 0.15f * Mathf.Pow(Mathf.Clamp01(1 - Mathf.Abs(angleOffset / 5)), 0.5f) * Mathf.Clamp01((forwardOffset * 100) / 20);
                */

                Vector2 targetPos = resultMarker.position + offset.y * resultMarker.forward + offset.x * resultMarker.right;
                Vector2 robotPos = NavigationAgent.main.state.position;
                Vector2 direction = robotPos - targetPos;
                float angleOffset = Vector2.SignedAngle(NavigationAgent.main.state.forward, -resultMarker.forward);
                float forwardOffset = Vector2.Dot(direction, resultMarker.forward);

                //Vector2 straightmovepath = 0.05f * resultMarker.forward;
                bool closeToTarget = forwardOffset < 0.05f;
                if (!closeToTarget) {
                    //direction -= straightmovepath;
                }
                //float offsetangle = Vector2.SignedAngle(resultMarker.forward, direction);

                //Vector2 targetdirection = Quaternion.Euler(0, 0, offsetangle) * direction;
                //Debug.DrawRay(new Vector3(robotPos.x, 0, robotPos.y), new Vector3(-targetdirection.x, 0, -targetdirection.y), Color.cyan);

                //var targetAngle = Vector2.SignedAngle(NavigationAgent.main.state.forward, targetdirection);
                float angularSpeed;
                float linearSpeed ;
                if (closeToTarget) {
                    var targetAngle = Vector2.SignedAngle(-NavigationAgent.main.state.forward, resultMarker.forward);
                    angularSpeed = Mathf.Clamp(targetAngle, -2, 2) * 0.05f;
                    linearSpeed = -(-0.05f - 0.1f * Mathf.Pow(Mathf.Clamp01(1 - Mathf.Abs(angleOffset / 5)), 0.5f) * Mathf.Clamp01(forwardOffset)) * 0.5f;

                } else {
                     angleOffset = Vector2.SignedAngle(Navigation.NavigationAgent.main.state.forward, -resultMarker.forward);// realRobot.transform.eulerAngles.y - (testVLMarker.main.vLMarkerTransform.eulerAngles.y - 90);
                     forwardOffset = Vector2.Dot(Navigation.NavigationAgent.main.state.position - resultMarker.position, resultMarker.forward) - offset.y;

                    var  targetAngle = -Mathf.Clamp(Vector2.Dot(Navigation.NavigationAgent.main.state.position - resultMarker.position, new Vector2(-resultMarker.forward.y, resultMarker.forward.x)), -0.05f, 0.05f) * 50 * 5;
                    targetAngle = Mathf.Clamp(targetAngle, -15, 15);
                     angularSpeed = -Mathf.Clamp(targetAngle - angleOffset, -2, 2) * 0.05f;
                     linearSpeed = -(-0.05f - 0.15f * Mathf.Pow(Mathf.Clamp01(1 - Mathf.Abs(angleOffset / 5)), 0.5f) * Mathf.Clamp01((forwardOffset * 100) / 20));
                }
                
                /*
                Debug.Log($"targetPos : {targetPos}");
                Debug.Log($"forwardOffset : {forwardOffset}");
                Debug.Log($"targetdirection : {targetdirection}");
                Debug.Log($"targetAngle : {targetAngle}");
                */

                if(float.IsNaN(linearSpeed) || float.IsNaN(angularSpeed)){
                    NavigationAgent.main.LogEvent("Docking code produced NAN " + linearSpeed + " " + angularSpeed);
                    AgvInterface.main.differentialDrive.SetTargetVelocity(0, 0);

                    throw new System.Exception("Docking code produced NAN " + linearSpeed + " " + angularSpeed);
                }

                AgvInterface.main.differentialDrive.SetTargetVelocity(linearSpeed * Navigation.NavigationAgent.main.settings.velocityMultiplyer, angularSpeed);

                if (forwardOffset < 0) {
                    AgvInterface.main.differentialDrive.SetTargetVelocity(0, 0);

                    break;
                }

                yield return new WaitForEndOfFrame();
            }

            yield return new WaitForEndOfFrame();
        } else {


            //t_cs = new List<Vector2>() { resultMarker.position, resultMarker.position + resultMarker.forward };
            //ICPLineRegistration.main.ShowLines(t_cs, Color.yellow, "10 avg");


            if (!stopDocking) {
                Debug.Log("Found Marker at " + resultMarker.position);
                var navigationHandle = Navigation.NavigationAgent.main.GoTo(resultMarker.position + marker.entryPos.x * resultMarker.right + marker.entryPos.y * resultMarker.forward, resultMarker.forward, false, true, context);
                while (!navigationHandle.done) {
                    yield return new WaitForEndOfFrame();
                    var cropedLaserPoints = FollowUnityPath.main.GetLaserData().Where(val => (val - stationPosition).magnitude < 0.5f).ToList();
                    //var newMarker = ICPLineRegistration.FindMarker(ICPLineRegistration.lvlMarker, cropedLaserPoints, resultMarker);
                    //if (newMarker != null) {
                    //    markerBuffer.Add(newMarker);
                    //}
                    var foundMarker = newMarkerDetection.DetectMarker(markerName, cropedLaserPoints, searchPos, out var newMarkerTransform); ;// ICPLineRegistration.FindMarker(ICPLineRegistration.lvlMarker, cropedLaserPoints, resultMarker);
                    if (foundMarker) {
                        markerBuffer.Add(new TruMarkerTransform(newMarkerTransform.GetPosition().AsVector2(), (newMarkerTransform.rotation * Vector3.forward).AsVector2()));
                    }
                }
            }
            retries = 0;
            while (!stopDocking && markerBuffer.Count < 30) {
                yield return new WaitForEndOfFrame();
                var cropedLaserPoints = FollowUnityPath.main.GetLaserData().Where(val => (val - stationPosition).magnitude < 0.5f).ToList();
                //var newMarker = ICPLineRegistration.FindMarker(ICPLineRegistration.lvlMarker, cropedLaserPoints, resultMarker);

                var foundMarker = newMarkerDetection.DetectMarker(markerName, cropedLaserPoints, searchPos, out var newMarkerTransform); ;// ICPLineRegistration.FindMarker(ICPLineRegistration.lvlMarker, cropedLaserPoints, resultMarker);
                if (foundMarker) {
                    markerBuffer.Add(new TruMarkerTransform(newMarkerTransform.GetPosition().AsVector2(), (newMarkerTransform.rotation * Vector3.forward).AsVector2()));
                } else {
                    retries++;
                    if (retries > 30) {
                        AgvInterface.main.differentialDrive.SetTargetVelocity(0, 0.2f);
                        yield return new WaitForSeconds(1f);
                        AgvInterface.main.differentialDrive.SetTargetVelocity(0, 0);
                        retries = 0;
                    }
                }
            }
            //Rotate back to Premarker position
            while (!stopDocking) {
                if (Vector2.Angle(resultMarker.forward, NavigationAgent.main.state.forward) > 5) {
                    AgvInterface.main.differentialDrive.SetTargetVelocity(0, 0.2f * Mathf.Sign(Vector2.SignedAngle(NavigationAgent.main.state.forward, resultMarker.forward)));
                    yield return null;
                } else {
                    AgvInterface.main.differentialDrive.SetTargetVelocity(0, 0);
                    break;
                }
            }

            int count = 0;
            while (!stopDocking) {
                var cropedLaserPoints = FollowUnityPath.main.GetLaserData().Where(val => (val - stationPosition).magnitude < 0.5f).ToList();
                //var newMarker = ICPLineRegistration.FindMarker(ICPLineRegistration.lvlMarker, cropedLaserPoints, resultMarker);
                //if (newMarker != null) {
                //    markerBuffer.Add(newMarker);
                //    if (markerBuffer.Count > 50) {
                //        markerBuffer.RemoveAt(0);
                //    }
                //}
                var foundMarker = newMarkerDetection.DetectMarker(markerName, cropedLaserPoints, searchPos, out var newMarkerTransform); ;// ICPLineRegistration.FindMarker(ICPLineRegistration.lvlMarker, cropedLaserPoints, resultMarker);
                if (foundMarker) {
                    markerBuffer.Add(new TruMarkerTransform(newMarkerTransform.GetPosition().AsVector2(), (newMarkerTransform.rotation * Vector3.forward).AsVector2()));
                    if (markerBuffer.Count > 50) {
                        markerBuffer.RemoveAt(0);
                    }
                }

                resultMarker.forward = new Vector2(markerBuffer.Average(val => val.forward.x), markerBuffer.Average(val => val.forward.y)).normalized;
                resultMarker.position = new Vector2(markerBuffer.Average(val => val.position.x), markerBuffer.Average(val => val.position.y));

                searchPos = Matrix4x4.TRS(new Vector3(resultMarker.position.x, 0, resultMarker.position.y), Quaternion.Euler(0, -Vector2.SignedAngle(new Vector2(0,1),resultMarker.forward), 0), Vector3.one);
                Debug.DrawRay(resultMarker.position.AsVector3(), resultMarker.forward.AsVector3(), Color.green); ;
                /*
                t_cs = new List<Vector2>() { resultMarker.position, resultMarker.position + resultMarker.forward };
                ICPLineRegistration.main.ShowLines(t_cs, Color.yellow, "50 avg " + count);
                count++;
                */
                /* old process
                float angleOffset = Vector2.SignedAngle(Navigation.NavigationAgent.main.state.forward, resultMarker.forward);// realRobot.transform.eulerAngles.y - (testVLMarker.main.vLMarkerTransform.eulerAngles.y - 90);
                float forwardOffset = Vector2.Dot(Navigation.NavigationAgent.main.state.position - resultMarker.position, resultMarker.forward) - offset.y;
                
                float targetAngle = -Mathf.Clamp(Vector2.Dot(Navigation.NavigationAgent.main.state.position - resultMarker.position, new Vector2(-resultMarker.forward.y, resultMarker.forward.x)), -0.05f, 0.05f) * 50 * 5;
                targetAngle = Mathf.Clamp(targetAngle, -15, 15);
                float angularSpeed = Mathf.Clamp(targetAngle - angleOffset, -2, 2) * 0.05f;
                float linearSpeed = -0.05f - 0.15f * Mathf.Pow(Mathf.Clamp01(1 - Mathf.Abs(angleOffset / 5)), 0.5f) * Mathf.Clamp01((forwardOffset * 100) / 20);
                */

                Vector2 targetPos = resultMarker.position + offset.y * resultMarker.forward + offset.x * resultMarker.right;
                Vector2 robotPos = NavigationAgent.main.state.position;
                Vector2 direction = robotPos - targetPos;
                float angleOffset = Vector2.SignedAngle(NavigationAgent.main.state.forward, resultMarker.forward);
                float forwardOffset = Vector2.Dot(direction, resultMarker.forward);

                Vector2 straightmovepath = 0.05f * resultMarker.forward;
                bool closeToTarget = forwardOffset < 0.05f;
                if (!closeToTarget) {
                    direction -= straightmovepath;
                }
                float offsetangle = Vector2.SignedAngle(resultMarker.forward, direction);

                Vector2 targetdirection = Quaternion.Euler(0, 0, offsetangle) * direction;
                Debug.DrawRay(new Vector3(robotPos.x, 0, robotPos.y), new Vector3(-targetdirection.x, 0, -targetdirection.y), Color.cyan);

                var targetAngle = Vector2.SignedAngle(NavigationAgent.main.state.forward, targetdirection);
                float angularSpeed;
                float linearSpeed ;
                if (closeToTarget) {
                    targetAngle = Vector2.SignedAngle(NavigationAgent.main.state.forward, resultMarker.forward);
                    angularSpeed = Mathf.Clamp(targetAngle, -2, 2) * 0.05f;
                    linearSpeed = (-0.05f - 0.1f * Mathf.Pow(Mathf.Clamp01(1 - Mathf.Abs(angleOffset / 5)), 0.5f) * Mathf.Clamp01(forwardOffset)) * 0.5f;

                } else {
                     angleOffset = Vector2.SignedAngle(Navigation.NavigationAgent.main.state.forward, resultMarker.forward);// realRobot.transform.eulerAngles.y - (testVLMarker.main.vLMarkerTransform.eulerAngles.y - 90);
                     forwardOffset = Vector2.Dot(Navigation.NavigationAgent.main.state.position - resultMarker.position, resultMarker.forward) - offset.y;

                     targetAngle = -Mathf.Clamp(Vector2.Dot(Navigation.NavigationAgent.main.state.position - resultMarker.position, new Vector2(-resultMarker.forward.y, resultMarker.forward.x)), -0.05f, 0.05f) * 50 * 5;
                    targetAngle = Mathf.Clamp(targetAngle, -15, 15);
                     angularSpeed = -Mathf.Clamp(targetAngle - angleOffset, -2, 2) * 0.05f;
                     linearSpeed = -0.05f - 0.15f * Mathf.Pow(Mathf.Clamp01(1 - Mathf.Abs(angleOffset / 5)), 0.5f) * Mathf.Clamp01((forwardOffset * 100) / 20);
                }
                
                /*
                Debug.Log($"targetPos : {targetPos}");
                Debug.Log($"forwardOffset : {forwardOffset}");
                Debug.Log($"targetdirection : {targetdirection}");
                Debug.Log($"targetAngle : {targetAngle}");
                */

                if(float.IsNaN(linearSpeed) || float.IsNaN(angularSpeed)){
                    NavigationAgent.main.LogEvent("Docking code produced NAN " + linearSpeed + " " + angularSpeed);
                    AgvInterface.main.differentialDrive.SetTargetVelocity(0, 0);

                    throw new System.Exception("Docking code produced NAN " + linearSpeed + " " + angularSpeed);
                }

                AgvInterface.main.differentialDrive.SetTargetVelocity(linearSpeed * Navigation.NavigationAgent.main.settings.velocityMultiplyer, angularSpeed);

                if (forwardOffset < 0) {
                    AgvInterface.main.differentialDrive.SetTargetVelocity(0, 0);

                    break;
                }

                yield return new WaitForEndOfFrame();
            }

            yield return new WaitForEndOfFrame();
        }
        AgvInterface.main.differentialDrive.SetTargetVelocity(0, 0);
    }
    //public IEnumerator DockLVLMarker(MapMarker marker, Mission context) {
    //
    //    Vector2 stationPosition = new Vector2(marker.x, marker.y);
    //    bool frontMarker = marker.isFrontMarker;
    //    Vector2 offset = marker.offsetTranslation;
    //    bool stopDocking = false;
    //    if (frontMarker) {
    //        AgvInterface.main.setSafetyState(SafetyState.Narrow);
    //        TruMarkerTransform resultMarker = null;
    //        Debug.Log("Station Position is " + stationPosition);
    //
    //        var sw = System.Diagnostics.Stopwatch.StartNew();
    //        {
    //            Navigation.NavigationDebug.DrawCircle(stationPosition, 1, Color.cyan);
    //
    //            var cropedLaserPoints = FollowUnityPath.main.GetLaserData().Where(val => (val - stationPosition).magnitude < 0.5f).ToList();
    //            Debug.Log("listLaserPoints count  " + AgvInterface.main.sensorFront.points.Count);
    //
    //
    //            resultMarker = ICPLineRegistration.FindMarker(ICPLineRegistration.lvlMarker, cropedLaserPoints);
    //            int markersCount = 0;
    //            for (int i = 0; i < 5; i++)
    //            {
    //                yield return new WaitForEndOfFrame();
    //                var cropedLaserPoints2 = FollowUnityPath.main.GetLaserData().Where(val => (val - stationPosition).magnitude < 0.5f).ToList();
    //                var newMarker = ICPLineRegistration.FindMarker(ICPLineRegistration.lvlMarker, cropedLaserPoints);
    //                if (newMarker != null)
    //                {
    //                    if (resultMarker != null)
    //                    {
    //                        resultMarker = newMarker;
    //                    }
    //                    else if ((newMarker.position - stationPosition).magnitude < (resultMarker.position - stationPosition).magnitude)
    //                    {
    //                        resultMarker = newMarker;
    //                    }
    //                }
    //                else
    //                {
    //                    i--;
    //                }
    //                if (sw.ElapsedMilliseconds > 15000)
    //                {
    //                    yield return context.WaitForErrorResolve("Could not find LVL Marker!");
    //                    sw.Restart();
    //                }
    //            }
    //        }
    //
    //        debugMarker = resultMarker;
    //        List<TruMarkerTransform> markerBuffer = new List<TruMarkerTransform>();
    //
    //        while (!stopDocking && markerBuffer.Count < 10) {
    //            yield return new WaitForEndOfFrame();
    //            var cropedLaserPoints = FollowUnityPath.main.GetLaserData().Where(val => (val - stationPosition).magnitude < 0.5f).ToList();
    //            var newMarker = ICPLineRegistration.FindMarker(ICPLineRegistration.lvlMarker, cropedLaserPoints, resultMarker);
    //            if (newMarker != null) {
    //                markerBuffer.Add(newMarker);
    //            }
    //        }
    //        resultMarker.forward = new Vector2(markerBuffer.Average(val => val.forward.x), markerBuffer.Average(val => val.forward.y)).normalized;
    //        resultMarker.position = new Vector2(markerBuffer.Average(val => val.position.x), markerBuffer.Average(val => val.position.y));
    //        if (!stopDocking) {
    //            Debug.Log("Found Marker at " + resultMarker.position);
    //            var navigationHandle = Navigation.NavigationAgent.main.GoTo(resultMarker.position + +marker.entryPos.x * resultMarker.right + marker.entryPos.y * resultMarker.forward, -resultMarker.forward, false, true, context);
    //
    //            while (!navigationHandle.done) {
    //                yield return new WaitForEndOfFrame();
    //                var cropedLaserPoints = FollowUnityPath.main.GetLaserData().Where(val => (val - stationPosition).magnitude < 0.5f).ToList();
    //                var newMarker = ICPLineRegistration.FindMarker(ICPLineRegistration.lvlMarker, cropedLaserPoints, resultMarker);
    //                if (newMarker != null) {
    //                    markerBuffer.Add(newMarker);
    //                }
    //            }
    //        }
    //
    //        while (!stopDocking && markerBuffer.Count < 30) {
    //            yield return new WaitForEndOfFrame();
    //            var cropedLaserPoints = FollowUnityPath.main.GetLaserData().Where(val => (val - stationPosition).magnitude < 0.5f).ToList();
    //            var newMarker = ICPLineRegistration.FindMarker(ICPLineRegistration.lvlMarker, cropedLaserPoints, resultMarker);
    //            if (newMarker != null) {
    //                markerBuffer.Add(newMarker);
    //            }
    //        }
    //
    //        while (!stopDocking) {
    //            var cropedLaserPoints = FollowUnityPath.main.GetLaserData().Where(val => (val - stationPosition).magnitude < 0.5f).ToList();
    //            var newMarker = ICPLineRegistration.FindMarker(ICPLineRegistration.lvlMarker, cropedLaserPoints, resultMarker);
    //            if (newMarker != null) {
    //                markerBuffer.Add(newMarker);
    //            }
    //            if (markerBuffer.Count > 50) {
    //                markerBuffer.RemoveAt(0);
    //            }
    //            Debug.Log("Marker Count " + markerBuffer.Count);
    //            resultMarker.forward = new Vector2(markerBuffer.Average(val => val.forward.x), markerBuffer.Average(val => val.forward.y)).normalized;
    //            resultMarker.position = new Vector2(markerBuffer.Average(val => val.position.x), markerBuffer.Average(val => val.position.y));
    //            float angleOffset = Vector2.SignedAngle(Navigation.NavigationAgent.main.state.forward, -resultMarker.forward);
    //            float forwardOffset = Vector2.Dot(Navigation.NavigationAgent.main.state.position - resultMarker.position, resultMarker.forward) - offset.y;
    //
    //            float targetAngle = -Mathf.Clamp(Vector2.Dot(Navigation.NavigationAgent.main.state.position - resultMarker.position, new Vector2(-resultMarker.forward.y, resultMarker.forward.x)), -0.05f, 0.05f) * 50 * 5;
    //            targetAngle = Mathf.Clamp(targetAngle, -15, 15);
    //            float angularSpeed = Mathf.Clamp(targetAngle - angleOffset, -2, 2) * 0.05f;
    //            float linearSpeed = -0.05f - 0.15f * Mathf.Pow(Mathf.Clamp01(1 - Mathf.Abs(angleOffset / 5)), 0.5f) * Mathf.Clamp01((forwardOffset * 100) / 20);
    //
    //            AgvInterface.main.differentialDrive.SetTargetVelocity(-linearSpeed, -angularSpeed);
    //
    //            if (forwardOffset < 0) {
    //                AgvInterface.main.differentialDrive.SetTargetVelocity(0, 0);
    //
    //                break;
    //            }
    //
    //            yield return new WaitForEndOfFrame();
    //        }
    //    } 
    //    else {
    //
    //        Debug.Log("Station Position is " + stationPosition);
    //        AgvInterface.main.setSafetyState(SafetyState.Narrow);
    //        TruMarkerTransform resultMarker = null;
    //        int retries = 0;
    //        do {
    //            Navigation.NavigationDebug.DrawCircle(stationPosition, 1, Color.cyan);
    //            var cropedLaserPoints = FollowUnityPath.main.GetLaserData().Where(val => (val - stationPosition).magnitude < 0.5f).ToList();
    //            for (int i = 0; i < cropedLaserPoints.Count - 1; i++) {
    //                Debug.DrawLine(cropedLaserPoints[i].AsVector3(), cropedLaserPoints[i + 1].AsVector3(), Color.cyan);
    //            }
    //
    //            resultMarker = ICPLineRegistration.FindMarker(ICPLineRegistration.lvlMarker, cropedLaserPoints);
    //            if (resultMarker == null)
    //            {
    //                retries++;
    //                if (retries > 30)
    //                {
    //                    AgvInterface.main.differentialDrive.SetTargetVelocity(0, 0.2f);
    //                    yield return new WaitForSeconds(1f);
    //                    AgvInterface.main.differentialDrive.SetTargetVelocity(0, 0);
    //                    retries = 0;
    //                }
    //            }
    //            yield return new WaitForEndOfFrame();
    //
    //        } while (resultMarker == null && !stopDocking);
    //
    //        debugMarker = resultMarker;
    //
    //        List<Vector2> t_cs = new List<Vector2>() { debugMarker.position, debugMarker.position + debugMarker.forward};
    //        ICPLineRegistration.main.ShowLines(t_cs, Color.yellow, "first marker");
    //
    //        List<TruMarkerTransform> markerBuffer = new List<TruMarkerTransform>();
    //
    //        while (!stopDocking && markerBuffer.Count < 10) {
    //            yield return new WaitForEndOfFrame();
    //            var cropedLaserPoints = FollowUnityPath.main.GetLaserData().Where(val => (val - stationPosition).magnitude < 0.5f).ToList();
    //            var newMarker = ICPLineRegistration.FindMarker(ICPLineRegistration.lvlMarker, cropedLaserPoints, resultMarker);
    //            if (newMarker != null) {
    //                markerBuffer.Add(newMarker);
    //            }
    //        }
    //        resultMarker.forward = new Vector2(markerBuffer.Average(val => val.forward.x), markerBuffer.Average(val => val.forward.y)).normalized;
    //        resultMarker.position = new Vector2(markerBuffer.Average(val => val.position.x), markerBuffer.Average(val => val.position.y));
    //        
    //
    //        //t_cs = new List<Vector2>() { resultMarker.position, resultMarker.position + resultMarker.forward };
    //        //ICPLineRegistration.main.ShowLines(t_cs, Color.yellow, "10 avg");
    //
    //
    //        if (!stopDocking) {
    //            Debug.Log("Found Marker at " + resultMarker.position);
    //            var navigationHandle = Navigation.NavigationAgent.main.GoTo(resultMarker.position + marker.entryPos.x * resultMarker.right + marker.entryPos.y * resultMarker.forward, resultMarker.forward, false, true, context);
    //            while (!navigationHandle.done) {
    //                yield return new WaitForEndOfFrame();
    //                var cropedLaserPoints = FollowUnityPath.main.GetLaserData().Where(val => (val - stationPosition).magnitude < 0.5f).ToList();
    //                var newMarker = ICPLineRegistration.FindMarker(ICPLineRegistration.lvlMarker, cropedLaserPoints, resultMarker);
    //                if (newMarker != null) {
    //                    markerBuffer.Add(newMarker);
    //                }
    //            }
    //        }
    //        retries = 0;
    //        while (!stopDocking && markerBuffer.Count < 30) {
    //            yield return new WaitForEndOfFrame();
    //            var cropedLaserPoints = FollowUnityPath.main.GetLaserData().Where(val => (val - stationPosition).magnitude < 0.5f).ToList();
    //            var newMarker = ICPLineRegistration.FindMarker(ICPLineRegistration.lvlMarker, cropedLaserPoints, resultMarker);
    //            if (newMarker != null)
    //            {
    //                markerBuffer.Add(newMarker);
    //            }
    //            else
    //            {
    //                retries++;
    //                if (retries > 30)
    //                {
    //                    AgvInterface.main.differentialDrive.SetTargetVelocity(0, 0.2f);
    //                    yield return new WaitForSeconds(1f);
    //                    AgvInterface.main.differentialDrive.SetTargetVelocity(0, 0);
    //                    retries = 0;
    //                }
    //            }
    //        }
    //        //Rotate back to Premarker position
    //        while (!stopDocking) {
    //            if(Vector2.Angle(resultMarker.forward, NavigationAgent.main.state.forward) > 5) {
    //                AgvInterface.main.differentialDrive.SetTargetVelocity(0, 0.2f * Mathf.Sign(Vector2.SignedAngle(NavigationAgent.main.state.forward, resultMarker.forward)));
    //                yield return null;
    //            } else {
    //                AgvInterface.main.differentialDrive.SetTargetVelocity(0, 0);
    //                break;
    //            }
    //        }
    //
    //        int count = 0;
    //        while (!stopDocking) {
    //            var cropedLaserPoints = FollowUnityPath.main.GetLaserData().Where(val => (val - stationPosition).magnitude < 0.5f).ToList();
    //            var newMarker = ICPLineRegistration.FindMarker(ICPLineRegistration.lvlMarker, cropedLaserPoints, resultMarker);
    //            if (newMarker != null) {
    //                markerBuffer.Add(newMarker);
    //                if (markerBuffer.Count > 50)
    //                {
    //                    markerBuffer.RemoveAt(0);
    //                }
    //            }
    //            resultMarker.forward = new Vector2(markerBuffer.Average(val => val.forward.x), markerBuffer.Average(val => val.forward.y)).normalized;
    //            resultMarker.position = new Vector2(markerBuffer.Average(val => val.position.x), markerBuffer.Average(val => val.position.y));
    //
    //            /*
    //            t_cs = new List<Vector2>() { resultMarker.position, resultMarker.position + resultMarker.forward };
    //            ICPLineRegistration.main.ShowLines(t_cs, Color.yellow, "50 avg " + count);
    //            count++;
    //            */
    //            /* old process
    //            float angleOffset = Vector2.SignedAngle(Navigation.NavigationAgent.main.state.forward, resultMarker.forward);// realRobot.transform.eulerAngles.y - (testVLMarker.main.vLMarkerTransform.eulerAngles.y - 90);
    //            float forwardOffset = Vector2.Dot(Navigation.NavigationAgent.main.state.position - resultMarker.position, resultMarker.forward) - offset.y;
    //            
    //            float targetAngle = -Mathf.Clamp(Vector2.Dot(Navigation.NavigationAgent.main.state.position - resultMarker.position, new Vector2(-resultMarker.forward.y, resultMarker.forward.x)), -0.05f, 0.05f) * 50 * 5;
    //            targetAngle = Mathf.Clamp(targetAngle, -15, 15);
    //            float angularSpeed = Mathf.Clamp(targetAngle - angleOffset, -2, 2) * 0.05f;
    //            float linearSpeed = -0.05f - 0.15f * Mathf.Pow(Mathf.Clamp01(1 - Mathf.Abs(angleOffset / 5)), 0.5f) * Mathf.Clamp01((forwardOffset * 100) / 20);
    //            */
    //            
    //            Vector2 targetPos = resultMarker.position + offset.y * resultMarker.forward + offset.x * resultMarker.right;
    //            Vector2 robotPos = NavigationAgent.main.state.position;
    //            Vector2 direction = robotPos - targetPos;
    //            float angleOffset = Vector2.SignedAngle(NavigationAgent.main.state.forward, resultMarker.forward);
    //            float forwardOffset = Vector2.Dot(direction, resultMarker.forward);
    //            
    //            Vector2 straightmovepath = 0.45f * resultMarker.forward;
    //            bool closeToTarget = forwardOffset < 0.5f;
    //            if (!closeToTarget)
    //            {
    //                direction -= straightmovepath;
    //            }
    //            float offsetangle = Vector2.SignedAngle(resultMarker.forward, direction);
    //
    //            Vector2 targetdirection = Quaternion.Euler(0, 0, offsetangle) * direction;
    //            Debug.DrawRay(new Vector3(robotPos.x, 0, robotPos.y), new Vector3( -targetdirection.x ,0, -targetdirection.y), Color.cyan);
    //
    //            var targetAngle = Vector2.SignedAngle(NavigationAgent.main.state.forward, targetdirection);
    //            if (closeToTarget)
    //                targetAngle = Vector2.SignedAngle(NavigationAgent.main.state.forward, resultMarker.forward);
    //            float angularSpeed = Mathf.Clamp(targetAngle, -2, 2) * 0.05f;
    //            float linearSpeed = -0.05f - 0.1f * Mathf.Pow(Mathf.Clamp01(1 - Mathf.Abs(angleOffset / 5)), 0.5f) * Mathf.Clamp01(forwardOffset);
    //
    //            /*
    //            Debug.Log($"targetPos : {targetPos}");
    //            Debug.Log($"forwardOffset : {forwardOffset}");
    //            Debug.Log($"targetdirection : {targetdirection}");
    //            Debug.Log($"targetAngle : {targetAngle}");
    //            */
    //
    //            AgvInterface.main.differentialDrive.SetTargetVelocity(linearSpeed, angularSpeed);
    //
    //            if (forwardOffset < 0) {
    //                AgvInterface.main.differentialDrive.SetTargetVelocity(0, 0);
    //
    //                break;
    //            }
    //
    //            yield return new WaitForEndOfFrame();
    //        }
    //
    //        yield return new WaitForEndOfFrame();
    //    }
    //    AgvInterface.main.differentialDrive.SetTargetVelocity(0, 0);
    //}
}
