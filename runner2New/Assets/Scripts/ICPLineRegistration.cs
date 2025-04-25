using Navigation;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class ICPLineRegistration : MonoBehaviour {

    public GameObject lrPrefab;
    public Transform parentLines;

    public static ICPLineRegistration main;

    // 0: no log, 1 : debug, 2: dev mode
    public enum DebugMode
    {
        Log = 0,
        Debug = 1,
        Dev = 2,
    }
    public DebugMode debugMode;
    public int _debugMode { get { return (int)debugMode; } }

    private void Awake() {
        main = this;
    }

    // Start is called before the first frame update
    void Start() {
        //StartCoroutine(Demo());
    }

    // Update is called once per frame
    void Update() {
        if (testPrefilter) {
            GlobalRegistrationFilter(stationMarker, AgvInterface.main.sensorBack.worldPoints.Where(val => (val - transform.position.AsVector2()).magnitude < 1).ToList(), 0.05f, 5);
        }
    }


    public bool testPrefilter;

    public IEnumerator Demo() {

        var t_truMarker = PredefinedMarkers(1);
        var t_points = TestRealData(1);

        var e = CalculateError(t_truMarker, t_points);

        if (_debugMode >= 1) {
            ShowLines(t_points, Color.red);
        }
        yield return new WaitForSeconds(1);
        Debug.Log(Time.realtimeSinceStartup.ToString("F5"));
        //ICPLine(t_truMarker, t_points);
        Debug.Log(Time.realtimeSinceStartup.ToString("F5"));
    }


    public static TruMarker lvlMarker = new TruMarker() {
        truLines = new List<TruLine> {
            new TruLine(new Vector2(0, 0), new Vector2(0.135f, 0)),
            new TruLine(new Vector2(0.135f, 0), new Vector2(0.135f + 0.185f / 2, -0.051f)),
            new TruLine(new Vector2(0.135f + 0.185f / 2, -0.051f), new Vector2(0.135f + 0.185f, 0)),
            new TruLine(new Vector2(0.135f + 0.185f, 0f), new Vector2(0.135f * 2 + 0.185f, 0)),
        },
        markerPoint = new Vector2(0.135f + 0.185f / 2, 0),
        dirMarker = new Vector2(0, 1.0f),
        dirXMarker = new Vector2(1, 0.0f),
    };


    public static TruMarker stationMarker = new TruMarker() {
        truLines = new List<TruLine> {
            new TruLine(new Vector2(-0.3f, 0.2f), new Vector2(-0.3f, -0.2f)),
            new TruLine(new Vector2(0.3f, -0.2f), new Vector2(0.3f, 0.2f)),
        },
        markerPoint = new Vector2(0, 0),
        dirMarker = new Vector2(0, 1.0f),
        dirXMarker = new Vector2(-1, 0.0f),
    };






    public TruMarker PredefinedMarkers(int t_typeMarker) {
        TruMarker t_truMarker = new TruMarker();

        // vl marker
        if (t_typeMarker == 0) {
            float l_leng = 0.35f;
            float v_leng = 0.262f;
            float depth = 0.077f;



            TruLine truLine1 = new TruLine(new Vector2(0.0f, 0), new Vector2(l_leng, 0.0f));
            TruLine truLine2 = new TruLine(new Vector2(l_leng, 0.0f), new Vector2(l_leng + v_leng / 2, -depth));
            TruLine truLine3 = new TruLine(new Vector2(l_leng + v_leng / 2, -depth), new Vector2(l_leng + v_leng, 0.0f));

            if (_debugMode >= 1) {
                ShowLines(truLine1.points, Color.red);
                ShowLines(truLine2.points, Color.red);
                ShowLines(truLine3.points, Color.red);
            }


            t_truMarker = new TruMarker() {
                truLines = new List<TruLine> { truLine1, truLine2, truLine3 }
            };

            t_truMarker.markerPoint = new Vector2(l_leng, 0.0f);
            t_truMarker.dirMarker = new Vector2(0, 1.0f);
            t_truMarker.dirXMarker = new Vector2(1, 0.0f);
        }
        // U shape
        else if (t_typeMarker == 1) {
            float l1_leng = 0.67f;
            float l2_leng = 0.63f;

            TruLine truLine1 = new TruLine(new Vector2(0, 0), new Vector2(0, l1_leng));
            TruLine truLine2 = new TruLine(new Vector2(0, l1_leng), new Vector2(l2_leng, l1_leng));
            TruLine truLine3 = new TruLine(new Vector2(l2_leng, l1_leng), new Vector2(l2_leng, 0));

            if (_debugMode >= 1) {
                ShowLines(truLine1.points, Color.red);
                ShowLines(truLine2.points, Color.red);
                ShowLines(truLine3.points, Color.red);
            }


            t_truMarker = new TruMarker() {
                truLines = new List<TruLine> { truLine1, truLine2, truLine3 }
            };

            t_truMarker.markerPoint = new Vector2(l2_leng / 2, l1_leng);
            t_truMarker.dirMarker = new Vector2(0, -1.0f);
            t_truMarker.dirXMarker = new Vector2(-1, 0.0f);

        }
        // lvl marker
        else if (t_typeMarker == 2) {
            float l1_leng = 0.67f;
            float l2_leng = 0.63f;

            TruLine truLine1 = new TruLine(new Vector2(0, 0), new Vector2(0.135f, 0));
            TruLine truLine2 = new TruLine(new Vector2(0.135f, 0), new Vector2(0.135f + 0.185f / 2, -0.051f));
            TruLine truLine3 = new TruLine(new Vector2(0.135f + 0.185f / 2, -0.051f), new Vector2(0.135f + 0.185f, 0));
            TruLine truLine4 = new TruLine(new Vector2(0.135f + 0.185f, 0f), new Vector2(0.135f * 2 + 0.185f, 0));

            if (_debugMode >= 1) {
                ShowLines(truLine1.points, Color.red);
                ShowLines(truLine2.points, Color.red);
                ShowLines(truLine3.points, Color.red);
                ShowLines(truLine4.points, Color.red);
            }


            t_truMarker = new TruMarker() {
                truLines = new List<TruLine> { truLine1, truLine2, truLine3, truLine4 }
            };

            t_truMarker.markerPoint = new Vector2(0.135f + 0.185f / 2, 0);
            t_truMarker.dirMarker = new Vector2(0, 1.0f);
            t_truMarker.dirXMarker = new Vector2(-1, 0.0f);

        }
        return t_truMarker;
    }


    public static List<Vector2> GlobalRegistrationFilter(TruMarker truMarker, List<Vector2> posPoints, float outlierRejectionRadius, int minPointCount) {
        Vector2 laserPose = NavigationAgent.main.state.position;
        if (Vector2.Angle(posPoints[0] - laserPose, posPoints[posPoints.Count - 1] - laserPose) < 0) {
            posPoints = posPoints.Reverse<Vector2>().ToList();
        }
        float distMarkerEndpoints = (truMarker.truLines[0].points[0] - truMarker.truLines[truMarker.truLines.Count - 1].points[1]).magnitude;
        float bestMatchFittness = float.MaxValue;
        float sqrOutlierRejectionRadius = outlierRejectionRadius * outlierRejectionRadius;
        List<Vector2> bestMatchPoints = new List<Vector2>();
        Vector2 markerDirP0P1 = truMarker.truLines[truMarker.truLines.Count - 1].points[1] - truMarker.truLines[0].points[0];
        float bestAngle = 0;
        Vector2 bestTransformation = new Vector2();
        for (int i = 0; i < posPoints.Count; i++) {
            Vector2 p0 = posPoints[i];
            for (int j = i + minPointCount; j < posPoints.Count; j++) {
                Vector2 p1 = posPoints[j];
                Vector2 dirP0P1 = (p1 - p0).normalized;


                if (Mathf.Abs(((p0 - p1).magnitude - distMarkerEndpoints)) < outlierRejectionRadius) {

                    List<Vector2> currentPoints = posPoints.Skip(i).Take(j - i).ToList();
                    //if (Vector2.Dot(dirP0P1, markerDirP0P1) < 0) {
                    //    currentPoints.Reverse();
                    //    Vector3 pTemp0 = p0;
                    //    p0 = p1;
                    //    p1 = pTemp0;
                    //    dirP0P1 = -dirP0P1;
                    //}
                    //Debug.DrawLine(p0.AsVector3(), p1.AsVector3(), Color.red);
                    float angle = Vector2.SignedAngle(dirP0P1, markerDirP0P1);
                    Vector2 tranformation = truMarker.truLines[0].points[0] - p0;

                    List<Vector2> potentialMatchedPoints = new List<Vector2>();

                    float fittness = 0;
                    for (int k = 0; k < currentPoints.Count; k++) {
                        Vector2 pp = currentPoints[k];
                        Vector2 ppt = (Quaternion.Euler(0, 0, angle) * (pp + tranformation));

                        float lineFittness = outlierRejectionRadius;
                        for (int l = 0; l < truMarker.truLines.Count; l++) {
                            var line = truMarker.truLines[l];
                            float lineDist = GetLinePointDistance(line.points[0], line.points[1], ppt);
                            lineFittness = Mathf.Min(lineFittness, lineDist);
                        }
                        fittness += lineFittness * lineFittness;

                        if (lineFittness < outlierRejectionRadius) {
                            potentialMatchedPoints.Add(pp);
                        }
                    }
                    fittness += sqrOutlierRejectionRadius * (posPoints.Count - currentPoints.Count);
                    if (fittness < bestMatchFittness) {
                        bestMatchFittness = fittness;
                        bestMatchPoints = potentialMatchedPoints;
                        bestAngle = angle;
                        bestTransformation = tranformation;
                    }
                }
            }
        }

        for (int i = 0; i < posPoints.Count - 1; i++) {
            Debug.DrawLine(posPoints[i].AsVector3(),
                posPoints[i + 1].AsVector3(), Color.gray);
        }
        for (int i = 0; i < truMarker.truLines.Count; i++) {
            Debug.DrawLine(((Vector2)(Quaternion.Euler(0, 0, -bestAngle) * truMarker.truLines[i].points[0]) - bestTransformation).AsVector3(),
                ((Vector2)(Quaternion.Euler(0, 0, -bestAngle) * truMarker.truLines[i].points[1]) - bestTransformation).AsVector3(), Color.white);
        }
        for (int i = 0; i < bestMatchPoints.Count - 1; i++) {
            Debug.DrawLine(bestMatchPoints[i].AsVector3(), bestMatchPoints[i + 1].AsVector3(), Color.blue);

        }


        return bestMatchPoints;
    }

    public static TruMarkerTransform FindMarker(TruMarker truMarker, List<Vector2> posPoints, TruMarkerTransform previousTransform = null) {
        for (int i = 0; i < posPoints.Count - 1; i++) {
            Debug.DrawLine(posPoints[i].AsVector3(),
                posPoints[i + 1].AsVector3(), Color.green);
        }
        //Debug.Log("Icp posPoints count " + posPoints.Count);
        bool nextLine = true;
        //Vector2 dir = new Vector2(FollowUnityPath.main.realRobot.transform.forward.x, FollowUnityPath.main.realRobot.transform.forward.z).normalized;
        //Vector2 dirx = new Vector2(FollowUnityPath.main.realRobot.transform.right.x, FollowUnityPath.main.realRobot.transform.right.z);
        Vector2 laserPose = NavigationAgent.main.state.position;

        //float outlierRejectionRadius = 0.05f;
        //int minPointCount = 5;
        //if (Vector2.Angle(posPoints[0] - laserPose, posPoints[posPoints.Count -1] - laserPose) < 0) {
        //    posPoints = posPoints.Reverse<Vector2>().ToList();
        //}
        //List<Vector2> filteredPoints;
        //if(previousTransform == null) {
        //    filteredPoints = GlobalRegistrationFilter(truMarker, posPoints, outlierRejectionRadius, minPointCount);
        //} else {
        //    filteredPoints = new List<Vector2>();
        //    float angle = Vector2.SignedAngle(previousTransform.forward, truMarker.dirMarker);
        //    Vector2 transformation = -previousTransform.position + truMarker.markerPoint;
        //    for (int i = 0; i < posPoints.Count; i++) {
        //        var pp = posPoints[i];
        //        Vector2 ppt = Quaternion.Euler(0,0,angle) * (pp + transformation);
        //        for (int l = 0; l < truMarker.truLines.Count; l++) {
        //            var line = truMarker.truLines[l];
        //            float lineDist = GetLinePointDistance(line.points[0], line.points[1], ppt);
        //            if (lineDist < outlierRejectionRadius) {
        //                filteredPoints.Add(pp);
        //                break;
        //            }
        //        }
        //    }
        //}
        //
        //TruMarkerTransform result = null;
        //
        //if (filteredPoints.Count >= minPointCount) {
        //    var t_error = ICPLineRegistration.main.ICPLine(truMarker, filteredPoints, previousTransform, out result);
        //}



        float toleranceDistanceOldMarker = 0.1f;


        List<testVLMarker.Line> lines = new List<testVLMarker.Line>();
        for (int i = 0; i < posPoints.Count; i++) {

            nextLine = true;
            for (int j = 0; j < lines.Count; j++) {
                if (lines[j].CheckNewPointV2(new Vector3(posPoints[i].x, 0, posPoints[i].y))) {
                    nextLine = false;
                    break;
                }
            }

            if (nextLine) {
                lines.Add(new testVLMarker.Line(posPoints[i]));
            }
        }
        for (int i = 0; i < lines.Count; i++) {
            if (lines[i].points.Count < 4) {
                lines.RemoveAt(i);
                i--;
            }
        }





        TruMarkerTransform result = null;
        float min_error = 10000;
        foreach (var l in lines) {


            int numberPointforFilter = 1;

            List<Vector2> t_points = ICPLineRegistration.main.FilterLines(l.points.Select(val => val.AsVector2()).ToList(), numberPointforFilter);

            var t_error = ICPLineRegistration.main.ICPLine(truMarker, t_points, previousTransform, out var foundMarkerTransform);
            if (t_error < min_error && foundMarkerTransform != null) {
                if (previousTransform != null && (previousTransform.position - foundMarkerTransform.position).magnitude > toleranceDistanceOldMarker) {
                    continue;
                }
                result = foundMarkerTransform;
                min_error = t_error;
            }
        }
        if (min_error > 0.025f)//set bigger if the agv can't find the marker with better result
        {
            return null;
        }
        //Debug.Log(min_error);

        return result;

        //List<Vector2> t_points = lines.SelectMany(val => val.points.Select(val => val.AsVector2())).ToList();




        //List<Vector2> filteredPoints = new List<Vector2>();
        //if(foundMarkerTransform != null) {
        //    for (int j = 0; j < t_points.Count; j++) {
        //        Vector2 point = t_points[j];
        //        for (int i = 0; i < truMarker.truLines.Count; i++) {
        //            var line = truMarker.truLines[i];
        //            if (GetLinePointDistance(line.points[0], line.points[1], point) < 0.1f) {
        //                filteredPoints.Add(point);
        //                break;
        //            }
        //        }
        //        
        //    }
        //    t_error = ICPLineRegistration.main.ICPLine(truMarker, filteredPoints, previousTransform, out foundMarkerTransform);
        //}


        //return result;
    }
    public static float GetLinePointDistance(Vector2 A, Vector2 B, Vector2 P) {
        return (P - GetClosestPointOnLineSegment(A, B, P, out float delta)).magnitude;
    }
    public static Vector2 GetClosestPointOnLineSegment(Vector2 A, Vector2 B, Vector2 P, out float delta) {
        Vector2 AP = P - A;       //Vector from A to P   
        Vector2 AB = B - A;       //Vector from A to B  

        float magnitudeAB = AB.magnitude;     //Magnitude of AB vector (it's length squared)     
        float ABAPproduct = Vector2.Dot(AP, AB);    //The DOT product of a_to_p and a_to_b     
        delta = ABAPproduct / magnitudeAB; //The normalized "distance" from a to your closest point  

        if (delta < 0)     //Check if P projection is over vectorAB     
        {
            return A;

        } else if (delta > 1) {
            return B;
        } else {
            return A + AB * delta;
        }
    }
    public float ICPLine(TruMarker truMarker, List<Vector2> points, TruMarkerTransform previousTransform, out TruMarkerTransform result) {
        if (points.Count > 4) {
            points.RemoveRange(0, 2);
            points.RemoveRange(points.Count - 3, 2);
        }

        float[] r = ICPLine(truMarker, points, (Transform)null, previousTransform == null);
        result = r[0] > 0.5f ? new TruMarkerTransform(new Vector2(r[2], r[3]), (new Vector2(r[4], r[5]) - new Vector2(r[2], r[3])).normalized) : null;
        return r[0] > 0.5f ? r[1] : float.MaxValue;


        //List<Vector2> markerPoints = new List<Vector2>();
        //for (int i = 0; i < truMarker.truLines.Count; i++) {
        //    var line = truMarker.truLines[i];
        //    var p0 = line.points[0];
        //    var p1 = line.points[1];
        //    int subdivisionCount = Mathf.CeilToInt((p0 - p1).magnitude / 0.01f);
        //    for (int j = 0; j < subdivisionCount; j++) {
        //        markerPoints.Add(Vector2.Lerp(p0, p1, (j - 0.5f) / subdivisionCount) - truMarker.markerPoint);
        //    }
        //}
        //
        //PclSharp.PointCloudOfXYZ markerCloud = new PclSharp.PointCloudOfXYZ();
        //for (int i = 0; i < markerPoints.Count; i++) {
        //    markerCloud.Add(markerPoints[i].AsPointXYZ());
        //}
        //
        //PclSharp.PointCloudOfXYZ srcCloud = new PclSharp.PointCloudOfXYZ();
        //for (int i = 0; i < points.Count; i++) {
        //    srcCloud.Add(points[i].AsPointXYZ());
        //}
        //PclSharp.Registration.IterativeClosestPointOfPointXYZ_PointXYZ icp = new PclSharp.Registration.IterativeClosestPointOfPointXYZ_PointXYZ();
        //icp.InputSource = srcCloud;
        //icp.InputTarget = markerCloud;
        //icp.MaxCorrespondenceDistance = 0.1f;
        //icp.MaximumIterations = 100;
        //var pointCloudOfNormal = new PclSharp.PointCloudOfXYZ();
        //pointCloudOfNormal.Add(new PclSharp.Struct.Normal())
    }



    float bestRotation = 0;
    public float[] ICPLine(TruMarker t_truMarker, List<Vector2> t_points, Transform transform_marker, bool isFirstTime = false) {
        Vector2 t_center_points = GetCenter(t_points);
        var first_tranlation = t_truMarker.GetCenter() - t_center_points;
        var t_init_point = TranslatePoints(t_points, first_tranlation);
        t_center_points = t_center_points + first_tranlation;

        if (FirstFilter(t_truMarker, t_init_point)) {
            if (_debugMode >= 2)
                ShowLines(t_init_point, Color.cyan);

            float[] rotation_value = new float[6] { 45, 90, 135, 180, -90, -45 };
            if (isFirstTime)
                rotation_value = new float[7] { bestRotation + 0, bestRotation + 2.5f, bestRotation - 2.5f, bestRotation + 5, bestRotation + 5, bestRotation - 10, bestRotation + 10 };
            //float[] rotation_value = new float[3] { 90, 180, -90 };

            List<float[]> result_gradient = new List<float[]>();
            float minValue = 100000;
            int index_min = 0;
            List<Vector2> t_init_point_1 = new List<Vector2>();

            for (int i = 0; i < rotation_value.Length; i++) {
                t_init_point_1 = RotatePoints(t_init_point, t_center_points, rotation_value[i]);
                var result = GradientDescent(t_truMarker, t_init_point_1);
                result_gradient.Add(result);
                if (result[0] < minValue) {
                    minValue = result[0];
                    index_min = i;
                }
            }

            if (!isFirstTime)
                bestRotation = rotation_value[index_min];


            if (_debugMode >= 1)
                Debug.Log("index_min: " + index_min + " rot: " + rotation_value[index_min] + " min value : " + result_gradient[index_min][0]);
            var best_results = RotatePoints(t_init_point, t_center_points, rotation_value[index_min]);
            best_results = TranslatePoints(best_results, new Vector2(result_gradient[index_min][1], result_gradient[index_min][2]));
            Vector2 t_center_best_result = GetCenter(best_results);
            best_results = RotatePoints(best_results, t_center_best_result, result_gradient[index_min][3]);
            if (_debugMode >= 1)
                ShowLines(best_results, Color.yellow);

            float t_error = Evaluation(t_truMarker, best_results);
            if (t_error < 0.1f) {
                // find inverse transformation
                List<Vector2> t_cs = new List<Vector2>() { t_truMarker.markerPoint, t_truMarker.markerPoint + t_truMarker.dirMarker, t_truMarker.markerPoint + t_truMarker.dirXMarker };

                if (_debugMode >= 1)
                    ShowLines(t_cs, Color.blue);

                t_cs = RotatePoints(t_cs, t_center_best_result, -result_gradient[index_min][3]);
                t_cs = TranslatePoints(t_cs, -1 * new Vector2(result_gradient[index_min][1], result_gradient[index_min][2]));
                t_cs = RotatePoints(t_cs, t_center_points, -rotation_value[index_min]);
                t_cs = TranslatePoints(t_cs, -1 * first_tranlation);

                if (_debugMode >= 1)
                    ShowLines(t_cs, Color.green);
                return new float[8] { 1, t_error, t_cs[0].x, t_cs[0].y, t_cs[1].x, t_cs[1].y, t_cs[2].x, t_cs[2].y };
            }

        }

        return new float[2] { 0, 0 };
    }


    private bool FirstFilter(TruMarker t_truMarker, List<Vector2> t_points) {
        float p_length = GetLengthPoints(t_points) / t_truMarker.GetLengthMarker();
        if (p_length > 0.6f && p_length < 1.4f) {
            return true;
        } else {
            return false;
        }

    }


    private float Evaluation(TruMarker t_truMarker, List<Vector2> t_points) {
        // check length marker:
        float p_length = Mathf.Abs(t_truMarker.GetLengthMarker() - GetLengthPoints(t_points)) / t_truMarker.GetLengthMarker();

        int count_point_outsideLine = 0;

        float[] number_points_sections = new float[t_truMarker.truLines.Count];
        float[] error_sections = new float[t_truMarker.truLines.Count];
        float[] leng_sections = new float[t_truMarker.truLines.Count];
        float[] lengs_s_m = t_truMarker.GetLengthSections();



        for (int i = 0; i < t_points.Count; i++) {
            var t_res = t_truMarker.GetIndexMinLine(t_points[i]);
            number_points_sections[(int)t_res[0]]++;
            error_sections[(int)t_res[0]] += t_res[1];
            if (i >= 1)
                leng_sections[(int)t_res[0]] += Vector2.Distance(t_points[i], t_points[i - 1]);
            if (!t_truMarker.truLines[(int)t_res[0]].IsNormalPointInside(t_points[i])) {
                count_point_outsideLine++;
            }
        }

        float sum_errors = 0;
        for (int i = 0; i < leng_sections.Length; i++) {
            if (number_points_sections[i] >= 1)
                error_sections[i] = error_sections[i] / number_points_sections[i];
            float t_p_l = leng_sections[i] / lengs_s_m[i];
            sum_errors += error_sections[i];
        }

        float p_badPoints = (float)count_point_outsideLine / (float)t_points.Count;

        if (_debugMode >= 1)
            Debug.Log("p_length: " + p_length.ToString("F5") + "; p_badPoints: " + p_badPoints.ToString("F5")
                + " ; leng: " + t_truMarker.GetLengthMarker().ToString("F5") + " ; leng points: " + GetLengthPoints(t_points).ToString("F5")
                + " count_point_outsideLine: " + count_point_outsideLine + "; sum_errors: " + sum_errors.ToString("F5"));

        return sum_errors;

    }

    public float GetLengthPoints(List<Vector2> t_points) {
        float leng = 0;
        for (int i = 0; i < t_points.Count - 1; i++) {
            leng += Vector2.Distance(t_points[i], t_points[i + 1]);
        }
        return leng;
    }

    public Vector2 GetCenter(List<Vector2> t_points) {
        Vector2 center = Vector2.zero;
        foreach (var p in t_points) {
            center += p;
        }
        center = center / t_points.Count;
        return center;
    }


    public float CalculateError(TruMarker t_marker, List<Vector2> t_points) {
        float summationDistance = 0;
        for (int i = 0; i < t_points.Count; i++) {
            summationDistance += t_marker.DistancePointLine(t_points[i]);
        }
        summationDistance = summationDistance / t_points.Count;
        //Debug.Log("summationDistance: " + summationDistance.ToString("F3"));
        return summationDistance;
    }

    public float CalculateErrorV2(TruMarker t_marker, List<Vector2> t_points) {
        float[] number_points_sections = new float[t_marker.truLines.Count];
        float[] error_sections = new float[t_marker.truLines.Count];


        for (int i = 0; i < t_points.Count; i++) {
            var t_res = t_marker.GetIndexMinLine(t_points[i]);
            number_points_sections[(int)t_res[0]]++;
            error_sections[(int)t_res[0]] += t_res[1];
        }

        float sum_errors = 0;
        for (int i = 0; i < error_sections.Length; i++) {
            if (number_points_sections[i] >= 1) {
                error_sections[i] = error_sections[i] / number_points_sections[i];
                sum_errors += error_sections[i];
            }
        }
        return sum_errors;
    }


    public float[] GradientDescent(TruMarker t_trumarker, List<Vector2> t_points) {
        float[] res = new float[4] { 0, 0, 0, 0 };
        Vector3 variable = new Vector3();
        float learningrate = 0.05f;
        float learningratez = 0.5f;

        List<Vector2> newpoints = new List<Vector2>();
        newpoints.AddRange(t_points);
        int count = 0;

        float lastError = CalculateError(t_trumarker, newpoints);

        float[] min_value = new float[4] { 100000, variable.x, variable.y, variable.z };
        Vector3 grad = Vector3.zero;
        Vector2 t_center_points = GetCenter(t_points);
        Vector2 translation = Vector2.zero;
        while (true) {
            grad = ErrorGradient(t_trumarker, newpoints, lastError, t_center_points + translation);

            variable.x = variable.x - learningrate * grad.x;
            variable.y = variable.y - learningrate * grad.y;
            variable.z = variable.z - learningratez * grad.z;

            translation.x = variable.x;
            translation.y = variable.y;

            newpoints.Clear();
            newpoints.AddRange(
                TransformPoints(t_points, translation, t_center_points + translation, variable.z));

            lastError = CalculateError(t_trumarker, newpoints);

            if (lastError < min_value[0]) {
                min_value = new float[4] { lastError, variable.x, variable.y, variable.z };
            }

            if (lastError < 0.005f) {
                break;
            }

            count++;
            if (count > 40)
            {
                break;
            }

            if (_debugMode >= 2) {
                Debug.Log("new transformation: " + variable.ToString("F5") + " ; lastError: " + lastError.ToString("F5"));
                ShowLines(newpoints, Color.blue);
            }
        }
        return min_value;
    }

    private float d_dist = 0.008f;
    private float d_angle = 0.01f;

    private List<Vector2> points_Gradient = new List<Vector2>();
    private Vector3 gradient_variable = Vector3.zero;
    private Vector3 diff_variable = Vector3.zero;

    public Vector3 ErrorGradient(TruMarker t_trumarker, List<Vector2> t_points, float t_currentError, Vector2 t_center_point) {
        points_Gradient = TranslatePoints(t_points, new Vector2(d_dist, 0));
        diff_variable.x = CalculateError(t_trumarker, points_Gradient);

        points_Gradient = TranslatePoints(t_points, new Vector2(0, d_dist));
        diff_variable.y = CalculateError(t_trumarker, points_Gradient);

        points_Gradient = RotatePoints(t_points, t_center_point, d_angle);
        diff_variable.z = CalculateError(t_trumarker, points_Gradient);

        gradient_variable = new Vector3((diff_variable.x - t_currentError) / d_dist, (diff_variable.y - t_currentError) / d_dist, (diff_variable.z - t_currentError) / d_angle);

        if (_debugMode >= 2)
            Debug.Log("gradient: " + gradient_variable.ToString("F5") + "; differror : " + diff_variable.ToString("F5"));

        return gradient_variable;
    }


    public void ShowLines(List<Vector2> t_points, Color t_c, string name = "") {
        List<Vector3> t_p = new List<Vector3>();
        foreach (var p in t_points) {
            t_p.Add(new Vector3(p.x, 0, p.y));
        }

        GameObject go = Instantiate(lrPrefab, parentLines);
        go.GetComponent<LineRenderer>().positionCount = t_p.Count;
        go.GetComponent<LineRenderer>().SetPositions(t_p.ToArray());
        go.GetComponent<LineRenderer>().startColor = t_c;
        go.GetComponent<LineRenderer>().endColor = t_c;
        if (name != "")
        {
            go.name = name;
        }
    }


    public List<Vector2> TranslatePoints(List<Vector2> t_points, Vector2 t_tran) {
        List<Vector2> new_points = new List<Vector2>();
        foreach (var p in t_points) {
            new_points.Add(p + t_tran);
        }
        return new_points;
    }

    public List<Vector2> RotatePoints(List<Vector2> t_points, Vector2 t_center, float angle) {
        List<Vector2> new_points = new List<Vector2>();
        float x = 0;
        float y = 0;
        float c = Mathf.Cos(angle);
        float s = Mathf.Sin(angle);

        foreach (var p in t_points) {
            x = c * (p.x - t_center.x) - s * (p.y - t_center.y) + t_center.x;
            y = s * (p.x - t_center.x) + c * (p.y - t_center.y) + t_center.y;

            new_points.Add(new Vector2(x, y));
        }
        return new_points;
    }

    public List<Vector2> TransformPoints(List<Vector2> t_points, Vector2 t_tran, Vector2 t_center, float angle) {
        List<Vector2> new_points = new List<Vector2>();
        float x = 0;
        float y = 0;
        float c = Mathf.Cos(angle);
        float s = Mathf.Sin(angle);

        foreach (var p in t_points) {
            x = c * (p.x + t_tran.x - t_center.x) - s * (p.y + t_tran.y - t_center.y) + t_center.x;
            y = s * (p.x + t_tran.x - t_center.x) + c * (p.y + t_tran.y - t_center.y) + t_center.y;
            new_points.Add(new Vector2(x, y));
        }
        return new_points;
    }


    private List<Vector2> filterPoints = new List<Vector2>();

    private List<Vector2> FilterLines(List<Vector2> t_l, int t_numberPointforFilter) {
        filterPoints.Clear();

        Vector2 ave = Vector2.zero;
        int count_v = 0;
        for (int i = 0; i < t_l.Count; i = i + t_numberPointforFilter) {
            ave = Vector2.zero;
            count_v = 0;
            for (int j = 0; j < t_numberPointforFilter; j++) {
                if (i + j < t_l.Count) {
                    ave.x += t_l[i + j].x;
                    ave.y += t_l[i + j].y;
                    count_v++;
                }
            }
            ave = ave / count_v;
            filterPoints.Add(ave);
        }
        return filterPoints;
    }



    private List<Vector2> TestRealData(int t_typerealdata) {
        List<Vector2> t_p = new List<Vector2>();
        if (t_typerealdata == 0) {
            t_p = new List<Vector2>()
        {
            new Vector2(42.7287f ,11.9326f),
            new Vector2(42.7251f ,11.9345f),
            new Vector2(42.7154f ,11.9347f),
            new Vector2(42.7385f ,11.9450f),
            new Vector2(42.7173f ,11.9418f),
            new Vector2(42.7155f ,11.9445f),
            new Vector2(42.7145f ,11.9474f),
            new Vector2(42.7183f ,11.9516f),
            new Vector2(42.7139f ,11.9537f),
            new Vector2(42.7138f ,11.9568f),
            new Vector2(42.7148f ,11.9603f),
            new Vector2(42.7156f ,11.9636f),
            new Vector2(42.7139f ,11.9663f),
            new Vector2(42.7006f ,11.9667f),
            new Vector2(42.6948f ,11.9687f),
            new Vector2(42.7016f ,11.9733f),
            new Vector2(42.7003f ,11.9763f),
            new Vector2(42.6932f ,11.9783f),
            new Vector2(42.7021f ,11.9830f),
            new Vector2(42.6909f ,11.9844f),
            new Vector2(42.6844f ,11.9867f),
            new Vector2(42.6826f ,11.9898f),
            new Vector2(42.6817f ,11.9930f),
            new Vector2(42.7059f ,11.9993f),
            new Vector2(42.6890f ,12.0005f),
            new Vector2(42.6827f ,12.0031f),
            new Vector2(42.6826f ,12.0063f),
            new Vector2(42.6694f ,12.0085f),
            new Vector2(42.6867f ,12.0133f),
            new Vector2(42.6747f ,12.0157f),
            new Vector2(42.6748f ,12.0190f),
            new Vector2(42.6699f ,12.0221f),
            new Vector2(42.6750f ,12.0257f),
            new Vector2(42.6759f ,12.0291f),
            new Vector2(42.6664f ,12.0322f),
            new Vector2(42.6601f ,12.0355f),
            new Vector2(42.6602f ,12.0389f),
            new Vector2(42.6605f ,12.0424f),
            new Vector2(42.6592f ,12.0459f),
            new Vector2(42.6658f ,12.0492f),
            new Vector2(42.6567f ,12.0529f),
            new Vector2(42.6472f ,12.0567f),
            new Vector2(42.6554f ,12.0599f),
            new Vector2(42.6657f ,12.0629f),
            new Vector2(42.6634f ,12.0665f),
            new Vector2(42.6663f ,12.0697f),
            new Vector2(42.6640f ,12.0733f),
            new Vector2(42.6509f ,12.0779f),
            new Vector2(42.6774f ,12.0789f),
            new Vector2(42.6749f ,12.0826f),
            new Vector2(42.6712f ,12.0864f),
            new Vector2(42.6716f ,12.0897f),
            new Vector2(42.6777f ,12.0923f),
            new Vector2(42.6736f ,12.0963f),
            new Vector2(42.6790f ,12.0989f),
            new Vector2(42.6685f ,12.1039f),
            new Vector2(42.6881f ,12.1041f),
            new Vector2(42.6743f ,12.1099f),
            new Vector2(42.6904f ,12.1104f),
            new Vector2(42.6784f ,12.1160f),
            new Vector2(42.6922f ,12.1166f),
            new Vector2(42.6891f ,12.1206f),
            new Vector2(42.6921f ,12.1233f),
            new Vector2(42.6916f ,12.1268f),
            new Vector2(42.6800f ,12.1329f),
            new Vector2(42.7028f ,12.1307f),
            new Vector2(42.7062f ,12.1331f),
            new Vector2(42.6948f ,12.1394f),
            new Vector2(42.7084f ,12.1391f),
            new Vector2(42.7105f ,12.1417f),
            new Vector2(42.6959f ,12.1493f),
            new Vector2(42.7104f ,12.1484f),
            new Vector2(42.7131f ,12.1508f),
            new Vector2(42.7063f ,12.1564f),
            new Vector2(42.7017f ,12.1613f),
            new Vector2(42.7116f ,12.1613f),
            new Vector2(42.7262f ,12.1595f),
            new Vector2(42.7101f ,12.1687f),
            new Vector2(42.7170f ,12.1695f),
            new Vector2(42.7185f ,12.1723f),
            new Vector2(42.7278f ,12.1721f),
            new Vector2(42.7124f ,12.1816f),
            new Vector2(42.7232f ,12.1807f),
            new Vector2(42.7194f ,12.1857f),
            new Vector2(42.7184f ,12.1896f),
            new Vector2(42.7246f ,12.1904f),
            new Vector2(42.7200f ,12.1960f),
            new Vector2(42.7275f ,12.1960f),
            new Vector2(42.7205f ,12.2029f),
            new Vector2(42.7302f ,12.2018f),
            new Vector2(42.7085f ,12.2162f),
            new Vector2(42.7226f ,12.2128f),
            new Vector2(42.7200f ,12.2178f),
            new Vector2(42.7183f ,12.2225f),
            new Vector2(42.7312f ,12.2193f),
            new Vector2(42.7264f ,12.2257f),
            new Vector2(42.7273f ,12.2289f),
            new Vector2(42.7252f ,12.2340f),
            new Vector2(42.7353f ,12.2319f),
            new Vector2(42.7306f ,12.2385f),
            new Vector2(42.7298f ,12.2429f),
            new Vector2(42.7262f ,12.2491f),
            new Vector2(42.7251f ,12.2538f),
            new Vector2(42.7175f ,12.2628f),
            new Vector2(42.7156f ,12.2684f),
            new Vector2(42.7098f ,12.2766f),
            new Vector2(42.7272f ,12.2690f),
            new Vector2(42.7291f ,12.2720f),
            new Vector2(42.7165f ,12.2853f),
            new Vector2(42.7224f ,12.2855f),
            new Vector2(42.7166f ,12.2943f),
            new Vector2(42.7197f ,12.2965f),
            new Vector2(42.7193f ,12.3015f),
            new Vector2(42.7221f ,12.3040f),
            new Vector2(42.7210f ,12.3097f),
            new Vector2(42.7187f ,12.3164f),
            new Vector2(42.7259f ,12.3153f),
            new Vector2(42.7198f ,12.3253f),
            new Vector2(42.7154f ,12.3341f),
            new Vector2(42.7231f ,12.3326f),
            new Vector2(42.7245f ,12.3365f),
            new Vector2(42.7308f ,12.3361f),
            new Vector2(42.7119f ,12.3586f),
            new Vector2(42.7175f ,12.3590f),
            new Vector2(42.7211f ,12.3611f),
            new Vector2(42.7196f ,12.3682f),
            new Vector2(42.7199f ,12.3736f),
            new Vector2(42.7160f ,12.3834f),
            new Vector2(42.7187f ,12.3866f),
            new Vector2(42.7123f ,12.3993f),
            new Vector2(42.7243f ,12.3930f),
            new Vector2(42.7251f ,12.3983f),
            new Vector2(42.7215f ,12.4085f),
            new Vector2(42.7176f ,12.4193f),
            new Vector2(42.7247f ,12.4180f),
            new Vector2(42.7184f ,12.4318f),
            new Vector2(42.7220f ,12.4346f),
            new Vector2(42.7215f ,12.4421f),
            new Vector2(42.7220f ,12.4487f),
            new Vector2(42.7272f ,12.4496f),
            new Vector2(42.7235f ,12.4616f),
            new Vector2(42.7178f ,12.4764f),
            new Vector2(42.7177f ,12.4846f),
            new Vector2(42.7248f ,12.4831f),
            new Vector2(42.7201f ,12.4976f),
            new Vector2(42.7237f ,12.5010f)
        };

        } else if (t_typerealdata == 1) {
            t_p = new List<Vector2>()
        {
            new Vector2(-8.1579f,56.7957f),
            new Vector2(-8.1538f,56.8046f),
            new Vector2(-8.1511f,56.8041f),
            new Vector2(-8.1483f,56.8036f),
            new Vector2(-8.1457f,56.8031f),
            new Vector2(-8.1448f,56.7934f),
            new Vector2(-8.1422f,56.7928f),
            new Vector2(-8.1417f,56.7831f),
            new Vector2(-8.1370f,56.7917f),
            new Vector2(-8.1366f,56.7820f),
            new Vector2(-8.1341f,56.7813f),
            new Vector2(-8.1293f,56.7897f),
            new Vector2(-8.1243f,56.7981f),
            new Vector2(-8.1216f,56.7974f),
            new Vector2(-8.1190f,56.7966f),
            new Vector2(-8.1136f,56.8050f),
            new Vector2(-8.1081f,56.8132f),
            new Vector2(-8.1082f,56.8033f),
            new Vector2(-8.0996f,56.8204f),
            new Vector2(-8.0998f,56.8105f),
            new Vector2(-8.0909f,56.8275f),
            new Vector2(-8.0880f,56.8265f),
            new Vector2(-8.0816f,56.8348f),
            new Vector2(-8.0787f,56.8337f),
            new Vector2(-8.0684f,56.8516f),
            new Vector2(-8.0653f,56.8504f),
            new Vector2(-8.0584f,56.8585f),
            new Vector2(-8.0513f,56.8666f),
            new Vector2(-8.0405f,56.8829f),
            new Vector2(-8.0371f,56.8815f),
            new Vector2(-8.0298f,56.8888f),
            new Vector2(-8.0224f,56.8960f),
            new Vector2(-8.0147f,56.9034f),
            new Vector2(-8.0111f,56.9017f),
            new Vector2(-7.9940f,56.9277f),
            new Vector2(-7.9902f,56.9258f),
            new Vector2(-7.9818f,56.9331f),
            new Vector2(-7.9734f,56.9398f),
            new Vector2(-7.9603f,56.9551f),
            new Vector2(-7.9469f,56.9702f),
            new Vector2(-7.9330f,56.9855f),
            new Vector2(-7.9237f,56.9918f),
            new Vector2(-7.9096f,57.0063f),
            new Vector2(-7.8907f,57.0281f),
            new Vector2(-7.8812f,57.0334f),
            new Vector2(-7.8551f,57.0654f),
            new Vector2(-7.8400f,57.0785f),
            new Vector2(-7.8200f,57.0985f),
            new Vector2(-7.8044f,57.1111f),
            new Vector2(-7.6865f,57.2342f),
            new Vector2(-7.6744f,57.2376f),
            new Vector2(-7.6622f,57.2409f),
            new Vector2(-7.6498f,57.2440f),
            new Vector2(-7.6551f,57.2235f),
            new Vector2(-7.6548f,57.2109f),
            new Vector2(-7.6364f,57.2215f),
            new Vector2(-7.6301f,57.2165f),
            new Vector2(-7.6300f,57.2038f),
            new Vector2(-7.6301f,57.1912f),
            new Vector2(-7.6114f,57.2011f),
            new Vector2(-7.6053f,57.1959f),
            new Vector2(-7.6056f,57.1833f),
            new Vector2(-7.6061f,57.1707f),
            new Vector2(-7.5937f,57.1727f),
            new Vector2(-7.5878f,57.1673f),
            new Vector2(-7.5886f,57.1547f),
            new Vector2(-7.5829f,57.1493f),
            new Vector2(-7.5635f,57.1579f),
            new Vector2(-7.5647f,57.1453f),
            new Vector2(-7.5590f,57.1397f),
            new Vector2(-7.5604f,57.1272f),
            new Vector2(-7.5478f,57.1283f),
            new Vector2(-7.5423f,57.1225f),
            new Vector2(-7.5440f,57.1100f),
            new Vector2(-7.5242f,57.1175f),
            new Vector2(-7.5188f,57.1115f),
            new Vector2(-7.5208f,57.0990f),
            new Vector2(-7.5081f,57.0994f),
            new Vector2(-7.5103f,57.0869f),
            new Vector2(-7.5052f,57.0808f),
            new Vector2(-7.4925f,57.0809f),
            new Vector2(-7.4874f,57.0747f),
            new Vector2(-7.4901f,57.0623f),
            new Vector2(-7.4852f,57.0560f),
            new Vector2(-7.4725f,57.0557f),
            new Vector2(-7.4676f,57.0492f),
            new Vector2(-7.4628f,57.0428f),
            new Vector2(-7.4660f,57.0305f),
            new Vector2(-7.4613f,57.0240f),
            new Vector2(-7.4487f,57.0231f),
            new Vector2(-7.4441f,57.0165f),
            new Vector2(-7.4233f,57.0208f),
            new Vector2(-7.4351f,57.0031f),
            new Vector2(-7.4225f,57.0017f),
            new Vector2(-7.4181f,56.9948f),
            new Vector2(-7.4137f,56.9880f),
            new Vector2(-7.4011f,56.9861f),
            new Vector2(-7.3968f,56.9791f),
            new Vector2(-7.3839f,56.9771f),
            new Vector2(-7.3705f,56.9752f),
            new Vector2(-7.3756f,56.9627f),
            new Vector2(-7.3804f,56.9505f),
            new Vector2(-7.3582f,56.9532f),
            new Vector2(-7.3543f,56.9458f),
            new Vector2(-7.3597f,56.9334f),
            new Vector2(-7.3465f,56.9308f),
            new Vector2(-7.3333f,56.9280f),
            new Vector2(-7.3390f,56.9158f),
            new Vector2(-7.3354f,56.9082f),
            new Vector2(-7.3318f,56.9006f),
            new Vector2(-7.3187f,56.8973f),
            new Vector2(-7.3152f,56.8895f),
            new Vector2(-7.2924f,56.8901f),
            new Vector2(-7.2890f,56.8821f),
            new Vector2(-7.2954f,56.8701f),
            new Vector2(-7.2823f,56.8661f),
            new Vector2(-7.2791f,56.8580f),
            new Vector2(-7.2760f,56.8499f),
            new Vector2(-7.2729f,56.8418f),
            new Vector2(-7.2601f,56.8372f),
            new Vector2(-7.2473f,56.8324f),
            new Vector2(-7.2346f,56.8274f),
            new Vector2(-7.2416f,56.8156f),
            new Vector2(-7.2687f,56.7975f),
            new Vector2(-7.2762f,56.7861f),
            new Vector2(-7.3036f,56.7689f),
            new Vector2(-7.3012f,56.7610f),
            new Vector2(-7.3083f,56.7504f),
            new Vector2(-7.3250f,56.7374f),
            new Vector2(-7.3324f,56.7271f),
            new Vector2(-7.3481f,56.7149f),
            new Vector2(-7.3639f,56.7031f),
            new Vector2(-7.3809f,56.6912f),
            new Vector2(-7.3792f,56.6840f),
            new Vector2(-7.3969f,56.6725f),
            new Vector2(-7.4051f,56.6634f),
            new Vector2(-7.4139f,56.6544f),
            new Vector2(-7.4232f,56.6454f),
            new Vector2(-7.4325f,56.6366f),
            new Vector2(-7.4313f,56.6298f),
            new Vector2(-7.4302f,56.6231f),
            new Vector2(-7.4600f,56.6114f),
            new Vector2(-7.4495f,56.6063f),
            new Vector2(-7.4676f,56.5971f),
            new Vector2(-7.4856f,56.5881f),
            new Vector2(-7.4942f,56.5807f),
            new Vector2(-7.4935f,56.5745f),
            new Vector2(-7.5020f,56.5673f),
            new Vector2(-7.5197f,56.5594f),
            new Vector2(-7.5191f,56.5534f),
            new Vector2(-7.5186f,56.5474f),
            new Vector2(-7.5372f,56.5401f),
            new Vector2(-7.5368f,56.5343f),
            new Vector2(-7.5365f,56.5285f),
            new Vector2(-7.5465f,56.5222f),
            new Vector2(-7.5667f,56.5157f),
            new Vector2(-7.5563f,56.5104f),
            new Vector2(-7.5664f,56.5046f),
            new Vector2(-7.5664f,56.4990f),
            new Vector2(-7.5766f,56.4934f),
            new Vector2(-7.5766f,56.4879f),
            new Vector2(-7.5956f,56.4828f),
            new Vector2(-7.5863f,56.4772f),
            new Vector2(-7.5959f,56.4721f),
            new Vector2(-7.6055f,56.4672f),
            new Vector2(-7.6057f,56.4620f),
            new Vector2(-7.6061f,56.4568f),
            new Vector2(-7.6158f,56.4522f),
            new Vector2(-7.6162f,56.4470f),
            new Vector2(-7.6166f,56.4419f),
            new Vector2(-7.6267f,56.4377f),
            new Vector2(-7.6372f,56.4337f),
            new Vector2(-7.6377f,56.4287f),
            new Vector2(-7.6383f,56.4238f),
            new Vector2(-7.6389f,56.4188f),
            new Vector2(-7.6595f,56.4167f),
            new Vector2(-7.6602f,56.4119f),
            new Vector2(-7.6609f,56.4072f),
            new Vector2(-7.6617f,56.4024f),
            new Vector2(-7.6625f,56.3977f),
            new Vector2(-7.6733f,56.3948f),
            new Vector2(-7.6839f,56.3920f),
            new Vector2(-7.6751f,56.3855f),
            new Vector2(-7.6857f,56.3829f),
            new Vector2(-7.6771f,56.3762f),
            new Vector2(-7.6878f,56.3739f),
            new Vector2(-7.6888f,56.3693f),
            new Vector2(-7.6899f,56.3648f),
        };

        }
        return t_p;
    }


}
public class TruMarkerTransform {
    public Vector2 position;
    public Vector2 forward;
    public Vector2 right { get { return new Vector2(forward.y, -forward.x); } }

    public TruMarkerTransform(Vector2 position, Vector2 forward) {
        this.position = position;
        this.forward = forward;
    }
}
public class TruMarker {
    public List<TruLine> truLines = new List<TruLine>();


    public Vector2 markerPoint = Vector2.zero;
    public Vector2 dirMarker = Vector2.zero;
    public Vector2 dirXMarker = Vector2.zero;

    private float mindist = 1000000;
    private float t_l_dist = 0;
    public float tolerance = 0.1f;

    public float DistancePointLine(Vector2 t_p) {
        mindist = 1000000;
        t_l_dist = 0;
        foreach (var t in truLines) {
            t_l_dist = t.DistancePointLine(t_p);
            if (t_l_dist < mindist) {
                mindist = t_l_dist;
            }
        }
        return mindist;
    }

    public float[] GetIndexMinLine(Vector2 t_p) {
        mindist = 1000000;
        t_l_dist = 0;
        int index_min = 0;
        for (int i = 0; i < truLines.Count; i++) {
            t_l_dist = truLines[i].DistancePointLine(t_p);
            if (t_l_dist < mindist) {
                mindist = t_l_dist;
                index_min = i;
            }
        }
        return new float[2] { index_min, mindist };
    }

    public Vector2 GetCenter() {
        Vector2 center = Vector2.zero;
        foreach (var t in truLines) {
            center += (t.points[0] + t.points[1]) / 2;
        }
        center = center / truLines.Count;
        return center;
    }


    public float GetLengthMarker() {
        float leng = 0;
        foreach (var t in truLines) {
            leng += Vector2.Distance(t.points[0], t.points[1]);
        }
        return leng;
    }

    public float[] GetLengthSections() {
        float[] lengs = new float[truLines.Count];
        for (int i = 0; i < truLines.Count; i++) {
            lengs[i] = Vector2.Distance(truLines[i].points[0], truLines[i].points[1]);
        }
        return lengs;
    }

}


public class TruLine {
    public float m;
    public float h;
    public bool isparallelY = false;

    public List<Vector2> points = new List<Vector2>();

    private Vector2 dirLine = Vector2.zero;


    public TruLine(Vector2 t_p1, Vector2 t_p2) {
        points = new List<Vector2>();
        points.Add(t_p1);
        points.Add(t_p2);
        dirLine = t_p2 - t_p1;

        if (Mathf.Abs(t_p1.x - t_p2.x) > 0.0001f) {
            m = (t_p1.y - t_p2.y) / (t_p1.x - t_p2.x);
            h = t_p1.y - m * t_p1.x;
            isparallelY = false;
        } else {
            h = t_p1.x;
            isparallelY = true;
        }
    }

    public Vector2 GetPoseInLine(Vector2 t_pose) {
        if (isparallelY) {
            return new Vector2(h, t_pose.y);
        } else {
            return new Vector2(t_pose.x, m * t_pose.x + h);
        }
    }

    private float dist = 0;
    public float DistancePointLine(Vector2 t_point) {
        dist = 0;
        if (isparallelY) {
            dist = Mathf.Abs(t_point.x - h);
        } else {
            dist = Mathf.Abs(m * t_point.x + h - t_point.y) / Mathf.Sqrt(1 + m * m);
        }

        if (!IsNormalPointInside(t_point)) {
            dist = Mathf.Max(dist, Mathf.Min(Vector2.Distance(t_point, points[0]), Vector2.Distance(t_point, points[1])));
        }

        return dist;
    }

    public bool IsNormalPointInside(Vector2 t_p) {
        if (Vector2.Dot(points[0] - t_p, dirLine) * Vector2.Dot(points[1] - t_p, dirLine) > 0)
            return false;
        else
            return true;
    }

}

