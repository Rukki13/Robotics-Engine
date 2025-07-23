using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AgvSimulated : MonoBehaviour
{

    public WheelCollider leftWheel;
    public WheelCollider rightWheel;

    [Range(0,3)]
    public float targetLinearSpeed;


    public float linearVelocity;
    public float angularVelocity;

    [Range(-3,3)]
    public float leftTargetSpeed;
    [Range(-3,3)]
    public float rightTargetSpeed;

    public float torque;

    public Vector2 speed = Vector2.zero;
    public Vector2 actualSpeed = Vector2.zero;


    public Transform lineParent;


    public float cteCorrection = 1;
    public float angleCorrection = 1;
    // Start is called before the first frame update
    void Start()
    {
        //leftWheel.brakeTorque = 10000000;
        //rightWheel.brakeTorque = 10000000;
    }

    // Update is called once per frame
    void FixedUpdate()
    {
        //ApplyTargetSpeed(rightWheel, rightTargetSpeed);
        //ApplyTargetSpeed(leftWheel, leftTargetSpeed);

        //speed.x = (rightWheel.rpm / 60) * rightWheel.radius * 2 * Mathf.PI;
        //speed.y = (leftWheel.rpm / 60) * leftWheel.radius * 2 * Mathf.PI;
        SetVelocity(linearVelocity, angularVelocity);

        //FollowPath();
        actualSpeed.x = GetComponent<Rigidbody>().GetPointVelocity(rightWheel.transform.position).magnitude;
        actualSpeed.y = GetComponent<Rigidbody>().GetPointVelocity(leftWheel.transform.position).magnitude;




        
    }

    public float segmentLenth = 0.5f;
    public float splineSegmentLength = 0.1f;

    public int currentIndex = 0;
    public int currentIndex2 = 0;
    void FollowPath() {












        

        List<Vector2> corners = new List<Vector2>();
        for (int i = 0; i < lineParent.childCount; i++) {
            corners.Add(new Vector2(lineParent.GetChild(i).position.x, lineParent.GetChild(i).position.z));
        }
        //for (int i = 0; i < corners.Count; i++) {
        //    var p0 = corners[i];
        //    var p1 = corners[(i + 1) % corners.Count];
        //    float length = (p0 - p1).magnitude;
        //
        //    int subDivs = Mathf.FloorToInt(length / segmentLenth);
        //
        //    for (int j = 1; j <= subDivs; j++) {
        //        corners.Insert(i + 1, Vector2.Lerp(p0, p1, j / (float)(subDivs + 1)));
        //        i++;
        //    }
        //}
        //
        //for (int i = 0; i < corners.Count; i++) {
        //    var p0 = corners[i];
        //    var p1 = corners[(i + 1) % corners.Count];
        //    DrawLine(p0, p1, Color.red);
        //}
        //
        //for (int i = 0; i < 4; i++) {
        //    var resampled = new List<Vector2>();
        //    for (int j = 1; j < corners.Count; j++) {
        //        resampled.Add((corners[j] + corners[(j + 1) % corners.Count]) / 2);
        //    }
        //    corners = resampled;
        //}
        for (int i = 0; i < lineParent.childCount; i++) {
            Debug.DrawLine(lineParent.GetChild(i).position, lineParent.GetChild((i + 1) % lineParent.childCount).position, new Color(0, 0, 1, 0.3f));
        }

        List<Vector2> spline = new List<Vector2>();
        for (int i = 0; i < corners.Count; i++) {

            Vector2 p0 = corners[(i - 1 + corners.Count) % corners.Count];
            Vector2 p1 = corners[i];
            Vector2 p2 = corners[(i + 1) % corners.Count];
            Vector2 p3 = corners[(i + 2) % corners.Count];


            //How many times should we loop?
            int loops =  Mathf.FloorToInt((p2 - p1).magnitude / splineSegmentLength);
            Vector2 lastPos = p1;
            spline.Add(p1);
            for (int j = 0; j < loops; j++) {
                //Which t position are we at?
                float t = j / (float)loops;

                //Find the coordinate between the end points with a Catmull-Rom spline
                Vector2 newPos = GetCatmullRomPosition(t, p0, p1, p2, p3);
                //Vector2 deriv = GetCatmullRomDeriv(t, p0, p1, p2, p3);
                //Vector2 dir = deriv.normalized;
                //Vector2 tangent = new Vector2(dir.y, -dir.x);

                //Vector2 deriv2 = GetCatmullRomDeriv2(t, p0, p1, p2, p3);


                //DrawLine(newPos, newPos + deriv * 0.1f, Color.yellow);


                ////DrawLine(newPos, newPos + new Vector2((newPos - lastPos).normalized.y, -(newPos - lastPos).normalized.x), Color.cyan);
                ////DrawLine(newPos, newPos + (Vector2.Dot(new Vector2(deriv.y, -deriv.x), deriv2 / deriv.magnitude) * new Vector2(deriv.y, -deriv.x)) * 0.1f, Color.red);
                //DrawLine(newPos, newPos + (deriv2 / deriv.magnitude) * 0.1f, Color.red);

                DrawLine(lastPos, newPos, Color.blue);
                spline.Add(newPos);


                //Draw this line segment
                lastPos = newPos;




            }
            float apm1 = Vector2.SignedAngle(p1 - p0, p2 - p1) / (((p1 - p0).magnitude + (p2 - p1).magnitude) / 2);
           
            DrawLine(p1, p1 + (p2 -p1).normalized * apm1 * Mathf.Deg2Rad / Mathf.PI, Color.black);
            DrawLine(lastPos, p2, Color.blue);

        }


        for (int i = 0; i < corners.Count; i++) {

            Vector2 p0 = corners[(i - 1 + corners.Count) % corners.Count];
            Vector2 p1 = corners[i];
            Vector2 p2 = corners[(i + 1) % corners.Count];
            Vector2 p3 = corners[(i + 2) % corners.Count];


         
            float t = 0;
            while(t < 1) {
                Vector2 newPos = GetCatmullRomPosition(t, p0, p1, p2, p3);
                //newPos = CatmullRom(t, p0, p1, p2, p3);
                Vector2 deriv = GetCatmullRomDeriv(t, p0, p1, p2, p3);
                Vector2 deriv2 = GetCatmullRomDeriv2(t, p0, p1, p2, p3);

                t += 0.1f / deriv.magnitude;
                DrawLine(newPos, newPos + new Vector2(deriv.y, -deriv.x) / deriv.magnitude, Color.yellow);
                //DrawLine(newPos, newPos + new Vector2(deriv.y, -deriv.x).normalized * ((deriv2.magnitude * (1- deriv.magnitude)) / (deriv.magnitude )), Color.red);
                DrawLine(newPos, newPos + new Vector2(-deriv.y, deriv.x).normalized  * Vector2.Dot(deriv2, new Vector2(deriv.y, -deriv.x).normalized)  *(0.1f / deriv.magnitude), Color.red);
            }
           

        }


        while (true){

            corners = spline;

            Vector2 agvPos = new Vector2(transform.position.x, transform.position.z);
            Vector2 agvdir = new Vector2(transform.forward.x, transform.forward.z).normalized;
            Vector2 agvSpeed = new Vector2(GetComponent<Rigidbody>().linearVelocity.x, GetComponent<Rigidbody>().linearVelocity.z);

            Vector2 p0 = corners[(currentIndex - 1 + corners.Count) % corners.Count];
            Vector2 p1 = corners[currentIndex];
            Vector2 p2 = corners[(currentIndex + 1) % corners.Count];
            Vector2 p3 = corners[(currentIndex + 2) % corners.Count];

            Vector2 p0p1 = p1 - p0;
            Vector2 p1p2 = p2 - p1;
            Vector2 p2p3 = p3 - p2;
            float length = p1p2.magnitude;
            float progress = Vector2.Dot(p1p2.normalized, agvPos - p1);

            Vector2 dir1 = (p0p1.normalized + p1p2.normalized) / 2;
            Vector2 dir2 = (p1p2.normalized + p2p3.normalized) / 2;
            Vector2 dir = p1p2.normalized;// Vector2.Lerp(dir1, dir2, progress / length).normalized;
            DrawLine(p1, p2, Color.cyan);
           
            Vector2 tangent = new Vector2(dir.y, -dir.x);
            Vector2 linePos = p1 + p1p2.normalized * progress;

            float cte = Vector2.Dot(tangent, agvPos - p1);

            float correctionAngle = Mathf.Atan(-pid.GetOutput(0, cte, Mathf.Clamp(sw.ElapsedMilliseconds,1,100)/1000.0f)) * Mathf.Rad2Deg;//pid.GetOutput(0, cte, Mathf.Min(0.1f,sw.ElapsedMilliseconds / 1000.0f) )
            sw.Restart();
            float pathSpeed = Mathf.Max(Vector2.Dot(dir, agvSpeed), 0);

            float angleError = Vector2.SignedAngle(agvdir, dir) + correctionAngle;

            float apm1 = Vector2.SignedAngle(p1 - p0, p2 - p1) / (((p1 - p0).magnitude + (p2 - p1).magnitude) / 2);
            float apm2 = Vector2.SignedAngle(p2 - p1, p3 - p2) / (((p2 - p1).magnitude + (p3 - p2).magnitude) / 2);
            float apm = Mathf.Lerp(apm1, apm2, progress / length);
            

            DrawLine(linePos, linePos + tangent * cte, Color.red);

            DrawLine(linePos, linePos + (Vector2)(Quaternion.Euler(0, 0, correctionAngle) * dir), Color.green);

            float lineAngularvelocity = pathSpeed * apm * Mathf.Deg2Rad * Mathf.Max(Mathf.Cos(angleError * Mathf.Deg2Rad), 0) * lineAngularMultiplier;
            linearVelocity = targetLinearSpeed * Mathf.Max(Mathf.Cos(angleError * Mathf.Deg2Rad), 0);
            angularVelocity = (useCorrect ? angleError : 0)* (angleCorrection) + (useLineAngular ? lineAngularvelocity : 0);

            SetVelocity(linearVelocity, angularVelocity);

            //add inv mul speed tangent with correction angle


            if (progress > length) {
                currentIndex = (currentIndex + 1) % corners.Count;
                continue;
            }

            break;
            //calc target angular velocity

        }


    }

    System.Diagnostics.Stopwatch sw = new System.Diagnostics.Stopwatch();
    public PID pid;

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
    [Range(0,3)]
    public float lineAngularMultiplier = 1;

    public bool useCorrect;
    public bool useLineAngular;






    void SetVelocity(float linear, float angular) {

        float axisLength = (rightWheel.transform.position - leftWheel.transform.position).magnitude;
        float steerCircle = Mathf.PI * axisLength;
        float rps = angular / (Mathf.PI * 2);

        float linAngular = steerCircle * rps;

        ApplyTargetSpeed(rightWheel, linear + linAngular);
        ApplyTargetSpeed(leftWheel, linear - linAngular);
    }

    void DrawLine(Vector2 a, Vector2 b, Color c) {
        Debug.DrawLine(new Vector3(a.x, 0, a.y), new Vector3(b.x, 0, b.y), c);
    }


    public void ApplyTargetSpeed(WheelCollider wheel, float targetSpeed) {
        float currentSpeed = (wheel.rpm / 60) * wheel.radius * 2 * Mathf.PI;
       
        if (targetSpeed == 0) {
            wheel.brakeTorque = torque;
            wheel.motorTorque = 0;

        } else {
            wheel.brakeTorque = 0;
            wheel.motorTorque = torque * Mathf.Clamp((targetSpeed - currentSpeed) * 10, -1,1) ;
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

                Vector2 c0 = positions[Mathf.Max(pointIndex,0)];
                Vector2 c1 = positions[pointIndex];
                Vector2 c2 = positions[Mathf.Min(positions.Count - 1, (pointIndex + 1))];
                Vector2 c3 = positions[Mathf.Min(positions.Count - 1, (pointIndex + 2))];

                float d1 = edgeDistances[pointIndex];
                float d2 = edgeDistances[Mathf.Min(positions.Count - 1, (pointIndex + 1))];


                float apm1 = Vector2.SignedAngle(c1 - c0, c2 - c1) / (((c1 - c0).magnitude + (c2 - c1).magnitude) / 2);
                float apm2 = Vector2.SignedAngle(c2 - c1, c3 - c2) / (((c2 - c1).magnitude + (c3 - c2).magnitude) / 2);



                // float a1 = anglesPerMeter[pointIndex];
                // float a2 = anglesPerMeter[Mathf.Min(positions.Count - 1, (pointIndex + 1))];

                float t = Vector2.Dot((c2 - c1).normalized, ap - c1) / (c2 - c1).magnitude;


                Vector2 pathPos = Vector2.Lerp(c1, c2, t);
                Vector2 pathDir = (Vector2.Lerp((c2 - c1).normalized, (c3 - c2).normalized, t)).normalized;
                Vector2 pathTangent = new Vector2(pathDir.y, -pathDir.x);
                float closestEdge = Mathf.Lerp(d1, d2, t);
                float cte = Vector2.Dot(ap - pathPos, pathTangent);
                float anglesPerMeter = Mathf.Lerp(apm1, apm2, t);

                if (t >= 1) {
                    pointIndex++;
                    if (pointIndex >= positions.Count - 1) {
                        done = true;
                        return new PathPoint(pathPos, pathDir, closestEdge, cte, anglesPerMeter);
                    }
                } else {
                    return new PathPoint(pathPos, pathDir, closestEdge, cte, anglesPerMeter);
                }
            }
        }


    }
    NavPath MakePath(List<Vector2> corners) {
        //List<float> anglesPerMeter = new List<float>();
        //for (int i = 0; i < corners.Count; i++) {
        //    Vector2 p0 = corners[Mathf.Max(i - 1, 0)];
        //    Vector2 p1 = corners[i];
        //    Vector2 p2 = corners[Mathf.Min(corners.Count - 1, (i + 1))];
        //    Vector2 p0p1 = (p1 - p0).normalized;
        //    Vector2 p1p2 = (p2 - p1).normalized;
        //
        //    float apm = Vector2.SignedAngle(p0p1, p1p2) / (0.5f * ((p2 - p1).magnitude + (p1 - p0).magnitude));
        //    anglesPerMeter.Add(apm);
        //}


     




        NavPath navPath = new NavPath();
        for (int i = 0; i < corners.Count; i++) {
            Vector2 p0 = corners[Mathf.Max(i - 1, 0)];
            Vector2 p1 = corners[i];
            Vector2 p2 = corners[Mathf.Min(corners.Count - 1, (i + 1))];
            Vector2 p3 = corners[Mathf.Min(corners.Count - 1, (i + 2))];

            

            float d1 = 0;//istances[i];
            float d2 = 0;//distances[Mathf.Min(corners.Count - 1, (i + 1))];

            //float apm1 = anglesPerMeter[i];
            //float apm2 = anglesPerMeter[Mathf.Min(corners.Count - 1, (i + 1))];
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
            //DrawLine(p1 - tangent1 * apm1 * 0.01f, p2 - tangent2 * apm2 * 0.01f, Color.cyan);
            DrawLine(p1 + tangent1 * d1, p2 + tangent2 * d2, Color.red);
            DrawLine(p1 - tangent1 * d1, p2 - tangent2 * d2, Color.red);


         

#endif
            //apm1 = Mathf.Abs(apm1);
            //apm2 = Mathf.Abs(apm2);
            //The start position of the line

            //The spline's resolution
            //Make sure it's is adding up to 1, so 0.3 will give a gap, but 0.2 will work
            float resolution = 0.2f;

            //How many times should we loop?
            int loops = Mathf.FloorToInt((p2 - p1).magnitude / resolution);

            for (int j = 1; j <= loops; j++) {
                //Which t position are we at?
                float t = j * resolution;

                //Find the coordinate between the end points with a Catmull-Rom spline
                Vector2 newPos = GetCatmullRomPosition(t, p0, p1, p2, p3);
                navPath.positions.Add(newPos);
                navPath.edgeDistances.Add(Mathf.Lerp(d1, d2, t));
                //Draw this line segment

            }
        }
        return navPath;
    }
    Vector2 GetCatmullRomIntegral(float t, Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3) {
        //The coefficients of the cubic polynomial (except the 0.5f * which I added later for performance)
        Vector2 a = 2f * p1;
        Vector2 b = p2 - p0;
        Vector2 c = 2f * p0 - 5f * p1 + 4f * p2 - p3;
        Vector2 d = -p0 + 3f * p1 - 3f * p2 + p3;

        //The cubic polynomial: a + b * t + c * t^2 + d * t^3
        Vector2 pos = 0.5f * (a * t + (b * t * t) / 2 + (c * t * t * t) / 3 + (d * t * t * t * t) / 4);
        return pos;
    }
    Vector2 GetCatmullRomPosition(float t, Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3) {
        //The coefficients of the cubic polynomial (except the 0.5f * which I added later for performance)
        Vector2 a = 2f * p1;
        Vector2 b = p2 - p0;
        Vector2 c = 2f * p0 - 5f * p1 + 4f * p2 - p3;
        Vector2 d = -p0 + 3f * p1 - 3f * p2 + p3;

        //The cubic polynomial: a + b * t + c * t^2 + d * t^3
        Vector2 pos = 0.5f * (a + (b * t) + (c * t * t) + (d * t * t * t));


        return pos;
    }
    Vector2 GetCatmullRomDeriv(float t, Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3) {
        //The coefficients of the cubic polynomial (except the 0.5f * which I added later for performance)
        Vector2 a = 2f * p1;
        Vector2 b = p2 - p0;
        Vector2 c = 2f * p0 - 5f * p1 + 4f * p2 - p3;
        Vector2 d = -p0 + 3f * p1 - 3f * p2 + p3;

        float b1 = b.x;
        float c1 = c.x;
        float d1 = d.x;
        float b2 = b.y;
        float c2 = c.y;
        float d2 = d.y;

        //The cubic polynomial: a + b * t + c * t^2 + d * t^3



        Vector2 pos = 0.5f * b + c * t + 1.5f * d * t * t;// 0.5f * (b + (c * 2 * t) + ( d * 3 * t * t)) ;
        return pos;
        pos.x = pos.x / Mathf.Sqrt((pos.x * pos.x) + (pos.y * pos.y)); ;// (0.5f * (b1 + t * (2 * c1 + 3 * d1 * t))) / Mathf.Sqrt(((0.5f * (b1 + t * (2 * c1 + 3 * d1 * t))) * (0.5f * (b1 + t * (2 * c1 + 3 * d1 * t)))) + ((0.5f * (b2 + t * (2 * c2 + 3 * d2 * t))) * (0.5f * (b2 + t * (2 * c2 + 3 * d2 * t)))));
        pos.y = pos.y / Mathf.Sqrt((pos.x * pos.x) + (pos.y * pos.y));

        pos = pos.normalized;
        return pos;
    }

    Vector2 GetCatmullRomDeriv2(float t, Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3) {
        //The coefficients of the cubic polynomial (except the 0.5f * which I added later for performance)
        Vector2 a = 2f * p1;
        Vector2 b = p2 - p0;
        Vector2 c = 2f * p0 - 5f * p1 + 4f * p2 - p3;
        Vector2 d = -p0 + 3f * p1 - 3f * p2 + p3;

        //The cubic polynomial: a + b * t + c * t^2 + d * t^3
        Vector2 pos =c + 3 *d *t;

        return pos;
        float b1 = b.x;
        float c1 = c.x;
        float d1 = d.x;
        float b2 = b.y;
        float c2 = c.y;
        float d2 = d.y;
        /*
         * derivative of (0.5*(b1+t*(2*c1+3*d1*t)))/sqrt(((0.5*(b1+t*(2*c1+3*d1*t)))*(0.5*(b1+t*(2*c1+3*d1*t))))+((0.5*(b2+t*(2*c2+3*d2*t)))*(0.5*(b2+t*(2*c2+3*d2*t)))))
         * 
         * 
         * 
          (0.5(2 c1 + 6 d1 t)) / 
            sqrt(0.25(b1 + t(2 c1 + 3 d1 t)) ^ 2 + 0.25(b2 + t(2 c2 + 3 d2 t)) ^ 2) - 
            (0.25(b1 + t(2 c1 + 3 d1 t))(0.5(2 c1 + 6 d1 t)(b1 + t(2 c1 + 3 d1 t)) + 0.5(2 c2 + 6 d2 t)(b2 + t(2 c2 + 3 d2 t)))) / 
            (0.25(b1 + t(2 c1 + 3 d1 t)) ^ 2 + 0.25(b2 + t(2 c2 + 3 d2 t)) ^ 2) ^ (3 / 2)
         */


        float t1 = 0.25f * (b1 + t *(2 *c1 + 3 *d1 * t));
        float t2 = 0.25f * (b2 + t *(2 *c2 + 3 *d2 * t));
        float sqrt1t2 = t1 * t1 + t2 * t2;

        float t3 = 0.5f *(2 * c1 + 6 *d1 *t)*(b1 + t*(2 *c1 + 3 * d1 * t));
        float t4 = 0.5f *(2 * c2 + 6 *d2 *t)*(b2 + t*(2 *c2 + 3 * d2 * t));
        float posx = (0.5f * (2 * c1 + 6 * d1 * t)) / Mathf.Sqrt(sqrt1t2) - (t1 * (t3 + t4)) / Mathf.Pow(sqrt1t2, 3.0f / 2.0f);
        float posy = (0.5f * (2 * c2 + 6 * d2 * t)) / Mathf.Sqrt(sqrt1t2) - (t2 * (t3 + t4)) / Mathf.Pow(sqrt1t2, 3.0f / 2.0f);

        return new Vector2(posx, posy);
    }


  
    Vector2 CatmullRom(float t, Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3) {
        float t0 = 0;
        float t1 = t0 + Mathf.Pow((p0 - p1).magnitude, 0.5f);
        float t2 = t1 + Mathf.Pow((p1 - p2).magnitude, 0.5f);
        float t3 = t2 + Mathf.Pow((p2 - p3).magnitude, 0.5f);
        

        Vector2 A1 = (t1 - t) / (t1 - t0) * p0 + (t - t0) / (t1 - t0) * p1;
        Vector2 A2 = (t2 - t) / (t2 - t1) * p1 + (t - t1) / (t2 - t1) * p2;
        Vector2 A3 = (t3 - t) / (t3 - t2) * p2 + (t - t2) / (t3 - t2) * p3;
        Vector2 B1 = (t2 - t) / (t2 - t0) * A1 + (t - t0) / (t2 - t0) * A2;
        Vector2 B2 = (t3 - t) / (t3 - t1) * A2 + (t - t1) / (t3 - t1) * A3;
        return (t2 - t) / (t2 - t1) * B1 + (t - t1) / (t2 - t1) * B2;
    }

    //Vector2 CatmullRomDeriv(float t, Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3) {
    //    float t0 = 0;
    //    float t1 = t0 + Mathf.Pow((p0 - p1).magnitude, 0.5f);
    //    float t2 = t1 + Mathf.Pow((p1 - p2).magnitude, 0.5f);
    //    float t3 = t2 + Mathf.Pow((p2 - p3).magnitude, 0.5f);
    //    Vector2 A1 = (t1 - t) / (t1 - t0) * p0 + (t - t0) / (t1 - t0) * p1;
    //    Vector2 A2 = (t2 - t) / (t2 - t1) * p1 + (t - t1) / (t2 - t1) * p2;
    //    Vector2 A3 = (t3 - t) / (t3 - t2) * p2 + (t - t2) / (t3 - t2) * p3;
        

    //    Vector2 A1_ = (1 / (t1 - t0)) * (p1 - p0);
    //    Vector2 A2_ = (1 / (t2 - t1)) * (p2 - p1);
    //    Vector2 A3_ = (1 / (t3 - t2)) * (p3 - p2);

    //    Vector2 B1 = (t2 - t) / (t2 - t0) * A1 + (t - t0) / (t2 - t0) * A2;
    //    Vector2 B2 = (t3 - t) / (t3 - t1) * A2 + (t - t1) / (t3 - t1) * A3;

    //    Vector2 B1 = (1 / (t2 - t0));
    //    Vector2 B2 = (t3 - t) / (t3 - t1) * A2 + (t - t1) / (t3 - t1) * A3;
    //    return (t2 - t) / (t2 - t1) * B1 + (t - t1) / (t2 - t1) * B2;
    //}

}
