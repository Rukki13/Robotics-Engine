using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

public class TestAgent : MonoBehaviour
{
    public Transform agentTransform;
    public Transform goal;
    public Mesh pointMesh;
    public Material pointMaterial;

    public float subDivisionLength;
    [Range(0, 10)]
    public int processingItterations;

    public float distanceStep;
    public float stopDistance;
    [Range(0, 10)]
    public float cteToAngle;
    [Range(0,1)]
    public float angleVel;
    [Range(0, 2)]
    public float linearVel;
    public bool startAgent;

    public float maxAngluarVel;

    public AnimationCurve edgeDistanceToMaxSpeed;
    public AnimationCurve anglesPerMeterToMaxSpeed;
    public AnimationCurve speedToFollowAccuracy;
    public AnimationCurve speedToMaxAngularVelocity;



    [Range(0.001f, 1)]
    public float acceleration = 0.1f;
    [Range(0.001f, 1)]
    public float decelleraton = 0.01f;
    void Start() {
        
    }
    // Start is called before the first frame update
   
    [Serializable]
    public class NavPath {
        public List<Vector2> positions = new List<Vector2>();
        public List<float> edgeDistances = new List<float>();
        public List<float> anglesPerMeter = new List<float>();

        public int pointIndex;
        public bool done;
        public PathPoint GetCurrentPathPoint(Vector3 agentPos) {
            Vector2 ap = new Vector2(agentPos.x, agentPos.z);

            while (true) {
                
                Vector2 c1 = positions[pointIndex];
                Vector2 c2 = positions[Mathf.Min(positions.Count - 1, (pointIndex + 1))];
                Vector2 c3 = positions[Mathf.Min(positions.Count - 1, (pointIndex + 2))];

                float d1 = edgeDistances[pointIndex];
                float d2 = edgeDistances[Mathf.Min(positions.Count - 1, (pointIndex + 1))];

                float a1 = anglesPerMeter[pointIndex];
                float a2 = anglesPerMeter[Mathf.Min(positions.Count - 1, (pointIndex + 1))];

                float t = Vector2.Dot((c2 - c1).normalized, ap - c1) / (c2 - c1).magnitude;


                Vector2 pathPos = Vector2.Lerp(c1, c2, t);
                Vector2 pathDir = (Vector2.Lerp((c2 - c1).normalized, (c3 - c2).normalized, t)).normalized;
                Vector2 pathTangent = new Vector2(pathDir.y, -pathDir.x);
                float closestEdge = Mathf.Lerp(d1, d2, t);
                float cte = Vector2.Dot(ap - pathPos, pathTangent);
                float anglePerMeter = Mathf.Lerp(a1, a2, t);

                if (t >= 1) {
                    pointIndex++;
                    if (pointIndex >= positions.Count-1) {
                        done = true;
                        return new PathPoint(pathPos, pathDir, closestEdge, cte, anglePerMeter);
                    }
                } else {
                    return new PathPoint(pathPos, pathDir, closestEdge, cte, anglePerMeter);
                }
            }
        }

       
    }
    [Serializable]
    public struct PathPoint {
        public Vector2 pos;
        public Vector2 dir;
        public float closestEdge;
        public float crossTrackError;
        public float anglesPerMeter;
        public PathPoint(Vector2 pos, Vector2 dir, float closestEdge, float crossTrackError, float anglesPerMeter) {
            this.pos = pos;
            this.dir = dir;
            this.closestEdge = closestEdge;
            this.crossTrackError = crossTrackError;
            this.anglesPerMeter = anglesPerMeter;
        }
    }


    public bool resetPid;
    public PID pid;
    public bool calcPath;
    public NavPath path;
    public bool followPath;

    public PathPoint DEBUG_PathPoint;

    public float targetLinearSpeed;


    [Header("PID Tuning")]
    public bool tunePid;
    public PidTuning pidTuning;


    [Serializable]
    public class PidTuning {
        [Range(0, 10)]
        public float radius;
        [Range(0, 3)]
        public float linearSpeed;
        public PID pid;

        public Transform pointsParent;
        public int currentIndex;
        public float followDist;


        public bool overlay;
        
        private List<float> overlayPoints = new List<float>();
        private List<float> samplePoints = new List<float>();
        public float progress;
        public float actualAngle;
        public float targetAngle;
        System.Diagnostics.Stopwatch stopwatch = new System.Diagnostics.Stopwatch();


        public float ky;
        public float ko;
        public void Update(Vector2 agentPos, Vector2 agentDir) {
            int pointCount = pointsParent.childCount;

            var t0 = pointsParent.GetChild(currentIndex).position;
            var t1 = pointsParent.GetChild((currentIndex + 1) % pointCount).position;

            Vector2 p0 = new Vector2(t0.x, t0.z);
            Vector2 p1 = new Vector2(t1.x, t1.z);
            DrawLine(p0, p1, Color.cyan);
            Vector2 dir = (p1 - p0).normalized;
            float length = (p1 - p0).magnitude;

            progress = Vector2.Dot(agentPos - p0, dir);

            //Vector2 nearestPathPoint = p0 + dir * lineProgress;

            Vector2 pathTangent = new Vector2(dir.y, -dir.x);
            float cte = Vector2.Dot(agentPos - p0, pathTangent);

            if(currentIndex < 2) {
                targetAngle = 0;
                actualAngle = Vector2.SignedAngle(dir, agentDir);
            } else {
                targetAngle = Mathf.Atan(cte / followDist) * Mathf.Rad2Deg;
                actualAngle = Vector2.SignedAngle(dir, agentDir);
            }

            
            float angleError = Vector2.SignedAngle(dir, agentDir) * Mathf.Deg2Rad;
            float offsetError = Vector2.Dot(agentPos - p0, pathTangent);


            samplePoints.Add(actualAngle - targetAngle);
            if (overlay) {
                overlay = false;
                overlayPoints.Clear();
                overlayPoints.AddRange(samplePoints);
            }
            //samplePoints.Add(cte);
            if (samplePoints.Count > 1000) {
                samplePoints.RemoveAt(0);
            }


            float angularSpeed = pid.GetOutput(targetAngle, actualAngle, Time.deltaTime);




            AgvInterface.main.differentialDrive.SetTargetVelocity(linearSpeed, angularSpeed / 180);
            //MiControlClient.main.SetTargetVelocity(linearSpeed, angularSpeed / 180);
           // MiControlClient.main.SetVelocity(linearSpeed * Mathf.Cos(angleError), ky *linearSpeed *offsetError + ko*linearSpeed * Mathf.Sin(angleError));


            if (progress > length) {
                currentIndex = (currentIndex + 1) % pointCount;
            }
        }

        public float debugErrorMul = 1;
        public void DebugDraw() {
            for (int i = 0; i < pointsParent.childCount -1; i++) {
                var t0 = pointsParent.GetChild(i).position;
                var t1 = pointsParent.GetChild(i + 1).position;
                Vector2 p0 = new Vector2(t0.x, t0.z);
                Vector2 p1 = new Vector2(t1.x, t1.z);
                DrawLine(p0, p1, Color.blue);
            }

            for (int i = 0; i < samplePoints.Count -1; i++) {
                Debug.DrawLine(pointsParent.position + (pointsParent.forward * i / 300.0f) + pointsParent.right * debugErrorMul *samplePoints[i], pointsParent.position + (pointsParent.forward * (i+1) / 300.0f) + pointsParent.right * debugErrorMul * samplePoints[i +1], new Color(1,0.5f,0));
            }
            for (int i = 0; i < overlayPoints.Count - 1; i++) {
                Debug.DrawLine(pointsParent.position + (pointsParent.forward * i / 300.0f) + pointsParent.right * debugErrorMul * overlayPoints[i], pointsParent.position + (pointsParent.forward * (i + 1) / 300.0f) + pointsParent.right * debugErrorMul * overlayPoints[i + 1], Color.cyan);
            }
        }
    }


    // Update is called once per frame
    void Update()
    {
        agentPos = new Vector2(agentTransform.position.x, agentTransform.position.z);
        Vector2 agentForward = new Vector2(agentTransform.right.x, agentTransform.right.z).normalized;
        pidTuning.DebugDraw();

        if (tunePid) {
            pidTuning.Update(agentPos, agentForward);
            return;
        }
        

        




        if (calcPath) {
            path = GetPath(agentTransform.position, goal.position);
        }
        
        //DrawLine(agentPos, agentPos + (Vector2)(Quaternion.Euler(new Vector3(0, 0, agentDir)) * new Vector2(1, 0)), Color.red);
        if (resetPid) {
            resetPid = false;
            pid = new PID(pid._kp, pid._ki, pid._kd);
        }
        if (path != null) {
            for (int i = 0; i < path.positions.Count - 1; i++) {
                DrawLine(path.positions[i], path.positions[i + 1], Color.blue);
            }



            if (followPath) {
                if (!path.done) {

                    var pathPoint = path.GetCurrentPathPoint(agentTransform.position);
                    DrawLine(agentPos, pathPoint.pos, Color.red);

                    DEBUG_PathPoint = pathPoint;

                    float targetAngle = Mathf.Atan(pathPoint.crossTrackError * cteToAngle) * Mathf.Rad2Deg;

                    DrawLine(agentPos, agentPos + (Vector2)(Quaternion.Euler(0, 0, targetAngle) * pathPoint.dir), Color.green);

                    float actualAngle = Vector2.SignedAngle(pathPoint.dir, agentForward);//  Mathf.Acos(Vector2.Dot(pathPoint.dir, agentForward));
                    DrawLine(agentPos, agentPos + (Vector2)(Quaternion.Euler(0, 0, actualAngle) * pathPoint.dir), Color.yellow);
                    DrawLine(agentPos, agentPos + pathPoint.dir, Color.blue);


                    float linearSpeed = Mathf.Min(anglesPerMeterToMaxSpeed.Evaluate(pathPoint.anglesPerMeter),
                                        Mathf.Min(edgeDistanceToMaxSpeed.Evaluate(pathPoint.closestEdge), 
                                        linearVel));
                    targetLinearSpeed = Mathf.Min(targetLinearSpeed + acceleration * Time.deltaTime, linearSpeed);

                    float angularSpeed = pid.GetOutput(targetAngle, actualAngle, Time.deltaTime);

                    
                    angularSpeed /= Mathf.Max(targetLinearSpeed, 0.1f);//MiControll has weird behaviour

                    //MiControlClient.main.SetVelocity(targetLinearSpeed, Mathf.Clamp(angularSpeed, -maxAngluarVel, maxAngluarVel));
                } else {
                    targetLinearSpeed = 0;
                    //MiControlClient.main.SetVelocity(0, 0);
                }
                //DriveConnection.main.PublishVelocity(new Vector3(linearSpeed, 0, 0), new Vector3(0, 0, angularSpeed), 0.0f, false, false);

            }
        }
        if (!followPath) {
            targetLinearSpeed = 0;
            //MiControlClient.main.SetVelocity(0, 0);
            //DriveConnection.main.PublishVelocity(new Vector3(0, 0, 0), new Vector3(0, 0, 0), 0.0f, false, false);

        }
    }



    public NavPath GetPath(Vector3 from, Vector3 to) {
        NavMeshPath path = new NavMeshPath();
        NavMesh.CalculatePath(from, to, NavMesh.AllAreas, path);

        var corners = path.corners.Select(val => new Vector2(val.x, val.z)).ToList();

        //subdividePath
        for (int i = 0; i < corners.Count - 1; i++) {
            var p0 = corners[i];
            var p1 = corners[i + 1];
            float length = (p0 - p1).magnitude;

            int subDivs = Mathf.FloorToInt(length / subDivisionLength);

            //for (int j = 1; j <= subDivs; j++) {
            //    corners.Insert(i+1,Vector3.Lerp(p0, p1, j / (float)(subDivs +1)));
            //    i++;
            //}
            for (int j = 1; j <= subDivs; j++) {
                corners.Insert(i + 1, Vector2.Lerp(p0, p1, j / (float)(subDivs + 1)));
                i++;
            }
        }

        bool resamplePingPong = false;
        //Processing
        for (int i = 0; i < processingItterations; i++) {
           
            for (int j = 1; j < corners.Count - 1; j++) {
                var p0 = corners[j];
                var p1 = corners[j + 1];
                var dir = (p1 - p0).normalized;
                var tangent = new Vector2(-dir.y, dir.x);
                NavMeshHit edgeHit;
                NavMesh.FindClosestEdge(new Vector3(p0.x, 0, p0.y), out edgeHit, NavMesh.AllAreas);
                if (edgeHit.distance < stopDistance) {
                    NavMeshHit moveHit;
                    Vector2 edgeHitNormal = new Vector2(edgeHit.normal.x, edgeHit.normal.z);
                    edgeHitNormal = (tangent * Vector3.Dot(tangent, edgeHitNormal));// Vector3.Reflect(edgeHit.normal, dir);
                    NavMesh.Raycast(new Vector3(p0.x, 0, p0.y), new Vector3(p0.x, 0, p0.y) + new Vector3(edgeHitNormal.x, 0, edgeHitNormal.y) * 1000, out moveHit, NavMesh.AllAreas);
                    p0 += edgeHitNormal * Mathf.Min(Mathf.Max(0, (moveHit.distance - edgeHit.distance) / 2), distanceStep) * (stopDistance - Mathf.Min(stopDistance, edgeHit.distance)) / stopDistance;// Mathf.Min(stopDistance, (edgeHit.distance + moveHit.distance)/2) * ((stopDistance - Mathf.Min(stopDistance, edgeHit.distance)) / stopDistance) ;
                    Debug.DrawRay(edgeHit.position, new Vector3(edgeHitNormal.x, 0, edgeHitNormal.y) * edgeHit.distance, new Color(1, 0.5f, 0));
                }
                corners[j] = p0;
            }

            var resampled = new List<Vector2>();
            resampled.Add(corners[0]);
            for (int j = (resamplePingPong ? 0 : 1); j < corners.Count - (resamplePingPong ? 1 : 2); j++) {
                resampled.Add((corners[j] + corners[j + 1]) / 2);
            }
            resampled.Add(corners[corners.Count - 1]);
            resamplePingPong = !resamplePingPong;
            corners = resampled;
        }




       


        List<float> edgeDistances = new List<float>();
        for (int j = 0; j < corners.Count; j++) {
            var p0 = corners[j];
            NavMesh.FindClosestEdge(new Vector3(p0.x, 0, p0.y), out NavMeshHit edgeHit, NavMesh.AllAreas);
            edgeDistances.Add(edgeHit.distance);
        }
        
        for (int i = 0; i < corners.Count; i++) {
            Graphics.DrawMesh(pointMesh, Matrix4x4.TRS(new Vector3(corners[i].x, 0, corners[i].y), Quaternion.identity, Vector3.one * 0.1f), pointMaterial, 0);
        }

        for (int i = 0; i < corners.Count - 1; i++) {
            DrawLine(corners[i], corners[i + 1], Color.green);
        }


        //DrawInterpolatedPath(corners);
        return MakeSpline(corners, edgeDistances);

    }





    public float agentSpeed;
    public float agentDir;
    public int pathPointIndex = 0;
    public Vector2 agentPos;


    Vector2 GetCatmullRomPosition(float t, Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3) {
        //The coefficients of the cubic polynomial (except the 0.5f * which I added later for performance)
        Vector2 a = 2f * p1;
        Vector2 b = p2 - p0;
        Vector2 c = 2f * p0 - 5f * p1 + 4f * p2 - p3;
        Vector2 d = -p0 + 3f * p1 - 3f * p2 + p3;

        //The cubic polynomial: a + b * t + c * t^2 + d * t^3
        Vector2 pos = 0.5f * (a + (b * t) + (c * t * t) + (d * t * t * t));
        Vector2 derivative = 0.5f * (b + t * (2 * c + 3 * d * t));


        return pos;
    }
    Vector2 GetCatmullRomDerivative(float t, Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3) {
        //The coefficients of the cubic polynomial (except the 0.5f * which I added later for performance)
        Vector2 a = 2f * p1;
        Vector2 b = p2 - p0;
        Vector2 c = 2f * p0 - 5f * p1 + 4f * p2 - p3;
        Vector2 d = -p0 + 3f * p1 - 3f * p2 + p3;

        //The cubic polynomial: a + b * t + c * t^2 + d * t^3
        Vector2 derivative = 0.5f * (b + t * (2 * c + 3 * d * t));


        return derivative;
    }
    NavPath MakeSpline(List<Vector2> corners, List<float> distances) {
        List<float> anglesPerMeter = new List<float>();
        for (int i = 0; i < corners.Count; i++) {
            Vector2 p0 = corners[Mathf.Max(i - 1, 0)];
            Vector2 p1 = corners[i];
            Vector2 p2 = corners[Mathf.Min(corners.Count - 1, (i + 1))];
            Vector2 p0p1 = (p1 - p0).normalized;
            Vector2 p1p2 = (p2 - p1).normalized;

            float apm = Vector2.SignedAngle(p0p1, p1p2) / (0.5f * ((p2 - p1).magnitude + (p1 - p0).magnitude));
            anglesPerMeter.Add(apm);
        }


        List<float> maxVelocities = new List<float>();
        for (int i = 0; i < corners.Count; i++) {
            maxVelocities.Add(Mathf.Min(anglesPerMeterToMaxSpeed.Evaluate(Mathf.Abs(anglesPerMeter[i])),
                                        Mathf.Min(edgeDistanceToMaxSpeed.Evaluate(distances[i]),
                                        linearVel)));
        }
        float currentMinVel = 0.1f;
        for (int i = corners.Count -1; i >= 0; i--) {

            currentMinVel = Mathf.Min(maxVelocities[i], currentMinVel + subDivisionLength * decelleraton);
            maxVelocities[i] = currentMinVel;
        }




        NavPath navPath = new NavPath();
        for (int i = 0; i < corners.Count; i++) {
            Vector2 p0 = corners[Mathf.Max(i - 1, 0)];
            Vector2 p1 = corners[i];
            Vector2 p2 = corners[Mathf.Min(corners.Count - 1, (i + 1))];
            Vector2 p3 = corners[Mathf.Min(corners.Count - 1, (i + 2))];

            float v1 = maxVelocities[i];
            float v2 = maxVelocities[Mathf.Min(corners.Count - 1, (i + 1))];

            float d1 = distances[i];
            float d2 = distances[Mathf.Min(corners.Count - 1, (i + 1))];

            float apm1 = anglesPerMeter[i];
            float apm2 = anglesPerMeter[Mathf.Min(corners.Count - 1, (i + 1))];
            //float tr1 = (p1 - p0).magnitude * 0.5f * Mathf.Tan(Vector2.Angle((p1 - p0).normalized, (p2 - p3).normalized) * Mathf.Deg2Rad);
            //float tr2 = (p3 - p2).magnitude * 0.5f * Mathf.Tan(Vector2.Angle((p2 - p1).normalized, (p3 - p2).normalized) * Mathf.Deg2Rad);
            //float tr1 = (0.25f * ((p2 - p1).magnitude + (p1 - p0).magnitude)) /  Mathf.Cos((90 -Vector2.Angle((p1 - p0).normalized, (p2 - p1).normalized)) * Mathf.Deg2Rad);
            //float tr2 = (0.25f * ((p2 - p1).magnitude + (p3 - p2).magnitude)) / Mathf.Cos((90 - Vector2.Angle((p2 - p1).normalized, (p3 - p2).normalized)) * Mathf.Deg2Rad);

            Vector2 p0p1 = (p1 - p0).normalized;
            Vector2 p1p2 = (p2 - p1).normalized;
            Vector2 p2p3 = (p3 - p2).normalized;


#if DEBUG
            Vector2 tangent1 = new Vector2(-(p0p1 + p1p2).y / 2, (p0p1 + p1p2).x / 2);
            Vector2 tangent2 = new Vector2(-(p1p2 + p2p3).y / 2, (p1p2 + p2p3).x / 2);
            DrawLine(p1 - tangent1 * apm1 * 0.01f, p2 - tangent2 * apm2 * 0.01f, Color.cyan);
            DrawLine(p1 + tangent1 * d1, p2 + tangent2 * d2, Color.red);
            DrawLine(p1 - tangent1 * d1, p2 - tangent2 * d2, Color.red);


            DrawLine(p1 + tangent1 * v1, p2 + tangent2 * v2, Color.green);
            DrawLine(p1 + tangent1 * 2, p2 + tangent2 * 2, Color.green);

#endif
            apm1 = Mathf.Abs(apm1);
            apm2 = Mathf.Abs(apm2);
            //The start position of the line

            //The spline's resolution
            //Make sure it's is adding up to 1, so 0.3 will give a gap, but 0.2 will work
            float resolution = 0.2f;

            //How many times should we loop?
            int loops = Mathf.FloorToInt(1f / resolution);

            for (int j = 1; j <= loops; j++) {
                //Which t position are we at?
                float t = j * resolution;

                //Find the coordinate between the end points with a Catmull-Rom spline
                Vector2 newPos = GetCatmullRomPosition(t, p0, p1, p2, p3);
                navPath.positions.Add(newPos);
                navPath.edgeDistances.Add(Mathf.Lerp(d1, d2, t));
                navPath.anglesPerMeter.Add(Mathf.Lerp(apm1, apm2, t));
                //Draw this line segment

            }
        }
        return navPath;
    }
    public static void DrawLine(Vector2 a, Vector2 b, Color col) {
        Debug.DrawLine(new Vector3(a.x, 0, a.y),
                new Vector3(b.x, 0, b.y), col);
    }



    [Serializable]
    public class PID {
        private float _p, _i, _d;
        public float _kp, _ki, _kd;
        private float _prevError;
        public bool reset;
        public PID(float p, float i, float d) {
            _kp = p;
            _ki = i;
            _kd = d;
        }

        public float GetOutput(float reference, float measurement, float deltaTime) {
            if (reset) {
                reset = false;
                _i = 0;
                _prevError = 0;
            }

            float currentError = reference - measurement;
            _p = currentError;
            _i += _p * deltaTime;
            _d = (_p - _prevError) / deltaTime;
            _prevError = currentError;

            return _p * _kp + _i * _ki + _d * _kd;
        }
    }



//    public class Agent {
//        
//float Nx = 3;
//float Ny = 1;
//        float Nu = 2;
//
//        float dt = 0.15f;
//        float[] x0 = new float[Nx];
//int Nsim = 200
//
//float vel_0 = 0.5f;
//
//float v_max =  0.5f;
//float v_min = -0.5f;
//float w_max =  2.5f;
//float w_min = -2.5f;
//
//        float[] xk = new float[Nx];
//float[] uk = new float[Nu]
//
//// Velocity control
//float  Kp_v = 0.5f;
//float  Ki_v = 0.0f;
//float  Kd_v = 0.0f;
//float  Kp_w = 2.0f;
//float  Ki_w = 0.0f;
//        float Kd_w = 0.0f;
//        PID pid_v = new PID(Kp_v, Ki_v, Kd_v, dt, v_max, v_min);
//        PID pid_w = new PID(Kp_w, Ki_w, Kd_w, dt, w_max, w_min);
//
//        float[] x_target = new float[-2.0, -2.0, 0.0];
//w_target_prev = 0.0
//
//for k in xrange(Nsim):
//    w_target = np.arctan2((x_target[1] - xk[1, k]), (x_target[0] - xk[0, k]))
//    w_target = np.unwrap([w_target_prev, w_target])[-1]
//    d_target = np.linalg.norm(x_target[:2]- xk[:2, k])
//
//    uk[0,k] = pid_v.get_output(d_target,0.0)
//    uk[1,k] = pid_w.get_output(w_target, xk[2, k])
//
//    print model_lego.vw2vlvr(*uk[:,k])
//
//    xk[:, k+1] = rk4.rk4(model_lego.differential_drive, xk[:,k], [uk[:,k]], dt, 50)
//    w_target_prev = w_target
//
//
//
//    }

}
