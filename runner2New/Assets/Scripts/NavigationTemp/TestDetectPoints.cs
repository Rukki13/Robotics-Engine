//using System.Collections;
//using System.Collections.Generic;
//using System.Linq;
//using UnityEngine;
//[ExecuteInEditMode]
//public class TestDetectPoints : MonoBehaviour
//{
//    public List<Vector2> points;
//
//    public bool getPoints;
//    // Start is called before the first frame update
//    void Start()
//    {
//    }
//    public List<Vector2> dirs;
//    public List<float> slopes;
//    public List<float> dists;
//    public List<float> distSlope;
//    public List<float> distCurv;
//    public List<Vector2> normals;
//
//    [Range(0,1)]
//    public float slopeCutoff;
//    [Range(0, 1)]
//    public float slopeCutoffMin;
//    [Range(0,1)]
//    public float distCutoff;
//
//    public float curvMul;
//
//
//    public Transform centerTransform;
//    public Vector2 center;
//
//    [Range(0,5)]
//    public int slopeSmoothSteps;
//    [Range(0,5)]
//    public int curvSmoothSteps;
//
//
//    public List<Vector2> defineShape = new List<Vector2>();
//    public List<Feature> matchShape = new List<Feature>();
//
//    // Update is called once per frame
//    void Update()
//    {
//
//        center = new Vector2(centerTransform.position.x, centerTransform.position.z);
//        if (getPoints) {
//            var followPath = FindObjectOfType<FollowUnityPath>();
//            points = followPath.listLaserPoints.ToList();
//        }
//
//        DrawLine(points, Color.gray);
//
//        var features = ExtractFeatures(points, center);
//        for (int i = 0; i < features.Count; i++) {
//            features[i].DebugDraw();
//        }
//
//        DrawLine(defineShape, Color.green);
//        matchShape = new List<Feature>();
//        for (int i = 0; i < defineShape.Count; i++) {
//            matchShape.Add(new Corner(defineShape[i]));
//            if (i < defineShape.Count - 1) {
//                matchShape.Add(new Line(defineShape[i], defineShape[i + 1]));
//            }
//        }
//
//        return;
//        dirs = new List<Vector2>();
//        for (int i = 0; i < points.Count -1; i++) {
//            dirs.Add((points[i + 1] - points[i]).normalized);
//        }
//
//        for (int i = 0; i < dirs.Count; i++) {
//            dirs[i] = (dirs[Mathf.Max(0, i - 1)] + dirs[i] + dirs[Mathf.Min(i + 1, dirs.Count - 1)]) / 3;
//        }
//        for (int i = 0; i < dirs.Count; i++) {
//            dirs[i] = (dirs[Mathf.Max(0, i - 1)] + dirs[i] + dirs[Mathf.Min(i + 1, dirs.Count - 1)]) / 3;
//        }
//        for (int i = 0; i < dirs.Count; i++) {
//            dirs[i] = (dirs[Mathf.Max(0, i - 1)] + dirs[i] + dirs[Mathf.Min(i + 1, dirs.Count - 1)]) / 3;
//        }
//        slopes = new List<float>();
//        for (int i = 0; i < dirs.Count - 1; i++) {
//            slopes.Add(Mathf.Max(0,Vector2.Dot(dirs[i + 1], dirs[i])));
//        }
//        DrawLine(points, slopes.Select(val => Color.Lerp(Color.green, Color.red, val)).ToList());
//        //for (int i = 0; i < dirs.Count - 1; i++) {
//        //    if (slopes[i] < slopeCutoff && slopes[i] > slopeCutoffMin && distCutoff > (points[i] - points[i + 1]).magnitude) {
//        //        DrawLine(points[i], points[i + 1], Color.blue);
//        //    }
//        //}
//        dists = new List<float>();
//        for (int i = 0; i < points.Count ; i++) {
//            dists.Add( points[i].magnitude);
//        }
//        
//        distSlope = new List<float>();
//        for (int i = 0; i < dists.Count; i++) {
//            distSlope.Add((dists[Mathf.Max(0, i - 1)] - dists[Mathf.Min(i + 1, dists.Count - 1)])/2);
//        }
//        for (int k = 0; k < slopeSmoothSteps; k++) {
//            for (int i = 0; i < distSlope.Count; i++) {
//                distSlope[i] = (distSlope[Mathf.Max(0, i - 1)]/2 + distSlope[i] + distSlope[Mathf.Min(i + 1, distSlope.Count - 1)]/2) / 2;
//            }
//        }
//        distCurv = new List<float>();
//        for (int i = 0; i < distSlope.Count; i++) {
//            distCurv.Add((distSlope[Mathf.Max(0, i - 1)] - distSlope[Mathf.Min(i + 1, distSlope.Count - 1)]) /2);
//        }
//        for (int k = 0; k < curvSmoothSteps; k++) {
//            for (int i = 0; i < distCurv.Count; i++) {
//                distCurv[i] = (distCurv[Mathf.Max(0, i - 1)] /2+ distCurv[i] + distCurv[Mathf.Min(i + 1, distCurv.Count - 1)]/2) / 2;
//            }
//        }
//        DrawLine(points, distCurv.Select(val => Color.Lerp(Color.green, Color.red, Mathf.Clamp01(val * curvMul))).ToList());
//
//        for (int i = 0; i < dirs.Count - 1; i++) {
//            if (slopes[i] < slopeCutoff && slopes[i] > slopeCutoffMin && distCurv[i] > curvMul && distCutoff > (points[i] - points[i + 1]).magnitude) {//
//                DrawLine(points[i], points[i + 1], Color.blue);
//            }
//        }
//        //normals = new List<Vector2>();
//        //for (int i = 0; i < points.Count -1; i++) {
//        //    Vector2 dir = (points[i] - points[i + 1]).normalized;
//        //    normals.Add(new Vector2(-dir.y, dir.x));
//        //    DrawLine((points[i] + points[i + 1]) / 2, (points[i] + points[i + 1]) / 2 + normals[i] * 0.01f, Color.blue);
//        //}
//
//
//        Color currDebugColor = Color.red;
//        bool pingPong = false;
//        pingPongs = 0;
//        List<Vector2> pingPongPoints = new List<Vector2>();
//        for (int i = 0; i < points.Count - 1; i++) {
//
//            if (pingPong != distCutoff > (points[i] - points[i + 1]).magnitude) {
//                DrawLine(points[i], (center - points[i]).normalized * 0.1f + points[i], Color.red);
//                pingPong = !pingPong;
//                pingPongs++;
//                pingPongPoints.Add(points[i]);
//            }
//        }
//
//
//        //for (int i = 0; i < pingPongPoints.Count; i++) {
//        //    var g0 = pingPongPoints[i];
//        //    for (int j = i+1; j < pingPongPoints.Count; j++) {
//        //        var g1 = pingPongPoints[j];
//        //
//        //        if(Mathf.Abs(gateDistance - (g0-g1).magnitude) < gateDistanceError) {
//        //            DrawLine(g0, g1, new Color(0.5f, 0.5f, 0));
//        //        }
//        //    }
//        //}
//
//        int i0 = 0;
//        int i1 = 0;
//        for (int i = 0; i < points.Count * points.Count && i1 < points.Count; i++) {
//            var p0 = points[i0];
//            var p1 = points[i1];
//            if (Mathf.Abs(gateDistance - (p0 - p1).magnitude) < gateDistanceError) {
//                DrawLine(p0, p1, new Color(0.5f, 0.5f, 0));
//            }
//
//            if ((p0 - p1).magnitude < gateDistance + gateDistanceError) {
//                i1++;
//            } else {
//                i0++;
//            }
//            
//
//        }
//    }
//
//    public float gateDistance = 0.6f;
//    public float gateDistanceError = 0.05f;
//    
//    public int pingPongs = 0;
//    protected static void DrawLine(Vector2 a, Vector2 b, Color col) {
//        Debug.DrawLine(new Vector3(a.x, 0, a.y), new Vector3(b.x, 0, b.y), col);
//    }
//
//    protected static void DrawCircle(Vector2 c, float r, Color col) {
//        int corners = 10;
//        Vector2 lastNormal = new Vector2(1, 0);
//        for (int i = 1; i < corners +1; i++) {
//            float delta = (i / (float)(corners)) * 2 * Mathf.PI;
//            Vector2 normal = new Vector2(Mathf.Cos(delta), Mathf.Sin(delta));
//
//            DrawLine(c + lastNormal * r, c + normal * r, col);
//
//            lastNormal = normal;
//        }
//    }
//
//    void DrawLine(List<Vector2> points, Color col) {
//        for (int j = 0; j < points.Count - 1; j++) {
//            Debug.DrawLine(new Vector3(points[j].x, 0, points[j].y),
//                new Vector3(points[j + 1].x, 0, points[j + 1].y), col);
//        }
//    }
//
//    void DrawLine(List<Vector2> points, List<Color> col) {
//        for (int j = 0; j < points.Count - 1; j++) {
//            Debug.DrawLine(new Vector3(points[j].x, 0, points[j].y),
//                new Vector3(points[j + 1].x, 0, points[j + 1].y), (col[Mathf.Min(j, col.Count - 1)] + col[Mathf.Min(j +1, col.Count - 1)])/2);
//        }
//    }
//
//
//    public abstract class Feature {
//
//        public abstract void DebugDraw();
//    }
//    public class Corner : Feature {
//        public Vector2 p;
//
//        public Corner(Vector2 p) {
//            this.p = p;
//        }
//
//        public override void DebugDraw() {
//            DrawCircle(p, 0.01f, Color.red);
//        }
//    }
//
//    public class Line : Feature {
//        public Vector2 p0;
//        public Vector2 p1;
//        public Vector2 center;
//        public float length;
//        public Vector2 tangent;
//        public Vector2 normal;
//        public Line(Vector2 p0, Vector2 p1) {
//            this.p0 = p0;
//            this.p1 = p1;
//            center = (p0 + p1)/2;
//            length = (p1 - p0).magnitude;
//            tangent = (p1 - p0) / length;
//            normal = new Vector2(tangent.y, -tangent.x);
//        }
//
//        public override void DebugDraw() {
//            DrawLine(p0, p1, Color.cyan);
//            DrawLine(center, center + normal * 0.05f, Color.cyan);
//        }
//
//        //public float Match(Feature feature) {
//        //    switch (feature) {
//        //        case Line l:
//        //            float alignmentScore = Mathf.Abs(Vector2.Dot(tangent, l.tangent));
//        //            float offsetScore = Mathf.Abs(Vector2.Dot(l.center - center, normal));
//        //            float overlapScore = 
//        //            break;
//        //        default:
//        //            return 0;
//        //    }
//        //}
//        //
//    }
//    public class Shadow : Line {
//        public Shadow(Vector2 p0, Vector2 p1) : base(p0, p1) {
//        }
//
//        public override void DebugDraw() {
//            DrawLine(p0, p1, Color.black);
//            DrawLine(center, center + normal * 0.05f, Color.black);
//        }
//
//    }
//
//
//    [Range(0,1)]
//    public float lineBreakDot;
//    [Range(0,1)]
//    public float cornerDot;
//
//    public List<Feature> ExtractFeatures(List<Vector2> points, Vector2 origin) {
//        var features = new List<Feature>();
//        int startIndex = 0;
//        Vector2 lineDir = Vector2.zero;
//        for (int i = 0; i < points.Count - 1; i++) {
//
//            Vector2 currentDir = (points[i + 1] - points[i]).normalized;
//            lineDir += currentDir;
//            bool cutoff = (points[i] - points[i + 1]).magnitude > distCutoff;
//
//            bool lineBreak = (Mathf.Abs(Vector2.Dot(currentDir, lineDir.normalized)) < lineBreakDot);
//            if (cutoff || lineBreak
//                ) {
//
//                int range = i - startIndex;
//                if (range > 2) {
//                    //startIndex = startIndex + 2 * pointBufferSize;
//                    //range = range - 4 * pointBufferSize;
//                    List<Vector2> linePoints = points.GetRange(startIndex, range);
//
//                    //remove Outliers
//                    //for (int j = 0; j < linePoints.Count - 1; j++) {
//                    //    if (Mathf.Abs(Vector2.Dot((linePoints[j + 1] - linePoints[j]).normalized, lineDir.normalized)) < 0.8f) {
//                    //        if (DEBUG_DrawLines) {
//                    //            DrawLine(linePoints[j + 1], linePoints[j], Color.magenta);
//                    //        }
//                    //        linePoints.RemoveAt(j);
//                    //        j--;
//                    //    }
//                    //}
//
//                    Vector2 p0 = linePoints[0];
//                    Vector2 p1 = linePoints[linePoints.Count - 1];
//
//                    Vector2 c0 = new Vector2();
//                    for (int j = 0; j < linePoints.Count / 2; j++) { c0 += linePoints[j]; }
//                    c0 /= linePoints.Count / 2;
//
//                    Vector2 c1 = new Vector2();
//                    for (int j = linePoints.Count / 2; j < linePoints.Count; j++) { c1 += linePoints[j]; }
//                    c1 /= linePoints.Count - (linePoints.Count / 2);
//
//
//
//                    Vector2 c = (c0 + c1) / 2;
//                    Vector2 d = (c1 - c0).normalized;
//                    var startPoint = (Vector2)Vector3.Project(p0 - c, d) + c;
//                    var endPoint = (Vector2)Vector3.Project(p1 - c, d) + c;
//
//                    //DrawLine(startPoint, endPoint, Color.cyan);
//                    //lines.Add(new Vector4(startPoint.x, startPoint.y, endPoint.x, endPoint.y));
//                    features.Add(new Line(startPoint, endPoint));
//                }
//                startIndex = i + 1;
//                lineDir = currentDir;
//            } else {
//                
//
//            }
//            if (!cutoff && lineBreak) {
//                features.Add(new Corner((points[i] + points[i + 1]) / 2));
//            }
//            //if ((points[i] - points[i + 1]).magnitude < distCutoff && (Mathf.Abs(Vector2.Dot(currentDir, lineDir.normalized)) < lineBreakDot)) {
//            //    DrawLine(points[i], points[i + 1], Color.green);
//            //}
//
//            if ((points[i] - points[i + 1]).magnitude > distCutoff) {
//                DrawLine(points[i], points[i + 1], Color.black);
//            }
//        }
//
//
//        //CorrectCornerPositions
//        Corner lastCorner = null;
//        Line lastLine = null;
//        for (int i = 0; i < features.Count; i++) {
//        
//            switch (features[i]) {
//                case Corner corner:
//                    if(lastLine != null) {
//                        if((lastLine.p1 - corner.p).magnitude < cornerCorrectCutoff) {
//                            corner.p = (Vector2)Vector3.Project((corner.p - lastLine.center), lastLine.tangent) + lastLine.center;
//                            //lastLine.p0 = corner.p;
//        
//                        }
//                    }
//        
//                    lastLine = null;
//                    lastCorner = corner;
//                    break;
//                case Line line:
//                    if (lastCorner != null) {
//                        if ((line.p0 - lastCorner.p).magnitude < cornerCorrectCutoff) {
//                            lastCorner.p = (Vector2)Vector3.Project((lastCorner.p - line.center), line.tangent) + line.center;
//                            //line.p1 = lastCorner.p;
//                        }
//                    }
//                    lastLine = line;
//                    lastCorner = null;
//                    break;
//            }
//        
//        }
//        lastCorner = null;
//        lastLine = null;
//        for (int i = 0; i < features.Count; i++) {
//
//            switch (features[i]) {
//                case Corner corner:
//                   if (lastLine != null) {
//                       if ((lastLine.p1 - corner.p).magnitude < lineConnectCutoff) {
//                           lastLine.p1 = corner.p;
//                   
//                       }
//                   }
//
//                    lastLine = null;
//                    lastCorner = corner;
//                    break;
//                case Line line:
//                    if (lastCorner != null) {
//                        if ((line.p0 - lastCorner.p).magnitude < lineConnectCutoff) {
//                            line.p0 = lastCorner.p;
//                        }
//                    }
//
//                    if(lastLine != null) {
//                        if((lastLine.p1 - line.p0).magnitude < lineConnectCutoff) {
//                            //features.RemoveAt(i);
//                            //lastLine.p1 = line.p1;
//                        }
//                    }
//                    lastLine = line;
//                    lastCorner = null;
//                    break;
//            }
//
//        }
//
//        return features;
//    }
//    [Range(0,1)]
//    public float lineConnectCutoff = 0.1f;
//    [Range(0, 1)]
//    public float cornerCorrectCutoff = 0.1f;
//    public Vector3 MatchFeatures(List<Feature> match, List<Feature> to) {
//
//
//        for (int i = 0; i < to.Count; i++) {
//
//            for (int j = 0; j < match.Count; j++) {
//
//            }
//
//        }
//
//
//
//    }
//
//
//
//}
//