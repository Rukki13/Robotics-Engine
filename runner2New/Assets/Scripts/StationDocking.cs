using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class StationDocking : MonoBehaviour {
    public static StationDocking main;


    [Header("StationParams")]
    public Vector2 stationWidthLength;
    public Vector2 sideMarkerMinMaxLength;
    public Vector2 backMarkerMinMaxLength;
    [Header("Percistence")]
    [Range(1, 30)]
    public int markerBufferSize = 30;


    [Header("FeatureExtraction")]
    [Range(0, 1)]
    public float lineBreakDot = 0.95f;
    [Range(0, 0.5f)]
    public float lineConnectDist = 0.1f;
    [Range(2, 20)]
    public int lineMinPointCount = 10;
    [Range(0, 1)]
    public float distanceCutoff = 0.06f;
    [Range(0, 1)]
    public float rightAngleError = 0.05f;
    [Range(0, 1)]
    public float sideMarkerPositioningError = 0.05f;
    [Range(0, 1)]
    public float cornerSearchError = 0.1f;

    [HideInInspector]
    public MobileStationTransform currentStation;


    public class MobileStationTransform {
        public Vector2 backCenter;
        public Vector2 forward;
        public Vector2 right;

        public MobileStationTransform(Vector2 center, Vector2 forward, Vector2 right) {
            this.backCenter = center;
            this.forward = forward;
            this.right = right;
        }
    }


    public class Line {
        public Vector2 p0;
        public Vector2 p1;
        public Vector2 center;
        public Vector2 direction;
        public float length;
        public Line(Vector2 p0, Vector2 p1) {
            this.p0 = p0;
            this.p1 = p1;
            center = (p0 + p1) / 2;
            direction = (p1 - p0).normalized;
            length = (p1 - p0).magnitude;
        }

        public Line(Vector2 p0, Vector2 p1, Vector2 center, Vector2 direction, float length) {
            this.p0 = p0;
            this.p1 = p1;
            this.center = center;
            this.direction = direction;
            this.length = length;
        }

        public void Merge(Line other) {
            p0 = (p0 + other.p0) / 2;
            p1 = (p1 + other.p1) / 2;
            center = (center + other.center) / 2;
            direction = (p1 - p0).normalized;
            length = (p1 - p0).magnitude;
        }

        public Line Clone() {
            return new Line(p0, p1, center, direction, length);
        }
    }


    private void Awake() {
        main = this;
    }


    List<List<Line>> potentialBackMarkersBuffer = new List<List<Line>>();
    List<List<Line>> potentialSideMarkersBuffer = new List<List<Line>>();

    public void StartNewSearch(Vector2 stationWidthLength, Vector2 sideMarkerMinMaxLength, Vector2 backMarkerMinMaxLength) {
        this.stationWidthLength = stationWidthLength;
        this.sideMarkerMinMaxLength = sideMarkerMinMaxLength;
        this.backMarkerMinMaxLength = backMarkerMinMaxLength;
        potentialBackMarkersBuffer.Clear();
        potentialSideMarkersBuffer.Clear();
        currentStation = null;
    }




    public bool TryFindClosestStation(List<Vector2> newLaserPointsFront, List<Vector2> newLaserPointsBack, Vector2 origin, Vector2 filterCenter, float filterRadius) {

        if (currentStation != null) {
            float filterSqrRadius = Mathf.Pow(Mathf.Max(stationWidthLength.x, stationWidthLength.y) * 1.5f, 2);
            filterCenter = currentStation.backCenter;// + currentStation.forward * stationWidthLength.y * 0.5f;
            newLaserPointsFront = newLaserPointsFront.Where(val => (val - filterCenter).sqrMagnitude < filterSqrRadius).ToList();
            newLaserPointsBack = newLaserPointsBack.Where(val => (val - filterCenter).sqrMagnitude < filterSqrRadius).ToList();
        } else {
            float filterSqrRadius = filterRadius * filterRadius;
            newLaserPointsFront = newLaserPointsFront.Where(val => (val - filterCenter).sqrMagnitude < filterSqrRadius).ToList();
            newLaserPointsBack = newLaserPointsBack.Where(val => (val - filterCenter).sqrMagnitude < filterSqrRadius).ToList();
        }

        DrawLines(newLaserPointsFront, Color.gray);
        DrawLines(newLaserPointsBack, Color.gray);

        ExtractLines(newLaserPointsFront, out var frontLines, out var frontCorners);
        ExtractLines(newLaserPointsBack, out var backLines, out var backCorners);
        var lines = frontLines.Concat(backLines).ToList();
        var corners = frontCorners.Concat(backCorners).ToList();
        DrawLines(lines, Color.white);


        var potentialBackMarkers = lines.Where(val => val.length > backMarkerMinMaxLength.x && val.length < backMarkerMinMaxLength.y).Where(val => Mathf.Abs(Vector2.Dot(val.direction.normalized, (val.center - origin).normalized)) < 0.5f).ToList();
        var potentialSideMarkers = lines.Where(val => val.length > sideMarkerMinMaxLength.x && val.length < sideMarkerMinMaxLength.y).Where(val => Mathf.Abs(Vector2.Dot(val.direction.normalized, (val.center - origin).normalized)) > 0.5f).ToList();

        potentialBackMarkersBuffer.Add(potentialBackMarkers);
        potentialSideMarkersBuffer.Add(potentialSideMarkers);

        if (potentialBackMarkersBuffer.Count > markerBufferSize) {
            potentialBackMarkersBuffer.RemoveRange(0, potentialBackMarkersBuffer.Count - markerBufferSize);
        }
        if (potentialSideMarkersBuffer.Count > markerBufferSize) {
            potentialSideMarkersBuffer.RemoveRange(0, potentialSideMarkersBuffer.Count - markerBufferSize);
        }

        potentialBackMarkers = potentialBackMarkersBuffer.SelectMany(l => l.Select(val => val.Clone())).ToList();
        potentialSideMarkers = potentialSideMarkersBuffer.SelectMany(l => l.Select(val => val.Clone())).ToList();

        MergeSameLines(potentialBackMarkers);
        MergeSameLines(potentialSideMarkers);



        DrawLines(potentialBackMarkers, Color.blue);
        DrawLines(potentialSideMarkers, Color.red);



        if (DEBUG_DrawLines) {
            for (int i = 0; i < potentialBackMarkers.Count; i++) {
                DrawLine(potentialBackMarkers[i].p0, potentialBackMarkers[i].p1, new Color(0, 0, 1, 1f));
            }
            for (int i = 0; i < potentialSideMarkers.Count; i++) {
                DrawLine(potentialSideMarkers[i].p0, potentialSideMarkers[i].p1, new Color(1, 0, 0, 1f));
            }
        }

        var stations = MatchMobileStations(potentialSideMarkers, corners, origin, currentStation == null);
        if (stations.Count > 0) {
            if (currentStation != null) {
                if((origin - currentStation.backCenter).magnitude >= sideMarkerMinMaxLength.y / 2 + Navigation.NavigationAgent.main.state.radius + 0.1f) {
                    var _closestStation = currentStation;
                    var filteredStations = stations.Where(val => (val.backCenter - _closestStation.backCenter).magnitude < 0.5f && Vector2.Dot(val.forward, _closestStation.forward) > 0.7f).ToList();

                    if (filteredStations.Count > 0) {
                        currentStation = stations.OrderBy(val => (val.backCenter - _closestStation.backCenter).magnitude).First();
                    }
                }
            } else {
                currentStation = stations.OrderBy(val => (val.backCenter + val.forward - origin).magnitude).First();
            }

            DrawStations(stations, new Color(0, 1, 0, 0.3f));

            return true;
        } else {
            return false;
        }
    }


    public List<MobileStationTransform> MatchMobileStations(List<Line> potentialSideMarkers, List<Vector2> corners, Vector2 origin, bool firstMatch) {
        var stations = new List<MobileStationTransform>();


        for (int i = 0; i < potentialSideMarkers.Count; i++) {
            var sidemarkerA = potentialSideMarkers[i];
            Vector2 stationCenter;
            Vector2 stationForward;
            //var sideMarkerNormalA = ((Vector2)Vector3.Cross(sidemarkerA.direction, new Vector3(0, 0, -1))).normalized;
            //
            //sideMarkerNormalA *= Mathf.Sign(Vector2.Dot(sideMarkerNormalA, origin - sidemarkerA.center));
            var sideMarkers = new List<Line>();
            for (int j = 0; j < potentialSideMarkers.Count; j++) {
                if (j == i) {
                    continue;
                }

                var sidemarkerB = potentialSideMarkers[j];


                if (Mathf.Abs(Vector3.Dot(sidemarkerA.direction, sidemarkerB.direction)) > 0.9f) {
                    var avgDir = (sidemarkerA.direction + sidemarkerB.direction).normalized;
                    if (Vector3.Dot(sidemarkerA.direction, sidemarkerB.direction) < 0) {
                        avgDir = (sidemarkerA.direction - sidemarkerB.direction).normalized;
                    }
                    var commonNormal = ((Vector2)Vector3.Cross(avgDir, new Vector3(0, 0, -1))).normalized;
                    var offset = sidemarkerA.center - sidemarkerB.center;
                    var projdistX = Mathf.Abs(Vector2.Dot(offset, commonNormal));
                    var projdistY = Mathf.Abs(Vector2.Dot(offset, avgDir));


                    if (projdistY < sideMarkerPositioningError && Mathf.Abs(projdistX - stationWidthLength.x) < sideMarkerPositioningError) {

                        var sidesCenter = (sidemarkerA.center + sidemarkerB.center) / 2;
                        stationForward = avgDir * Mathf.Sign(Vector2.Dot(avgDir, origin - sidesCenter));
                        stationCenter = sidesCenter;// sidesCenter(Vector2)Vector3.Project(sidemarkerA.center - sidesCenter, stationForward) + sidesCenter;

                        stations.Add(new MobileStationTransform(stationCenter, stationForward, ((Vector2)Vector3.Cross(stationForward, new Vector3(0, 0, 1))).normalized));

                    }
                }


                //var projdistY = Vector2.Dot(sidemarkerB.center - sidemarkerA.center, sideMarkerNormalA);
                //var projdistX = Vector2.Dot(sidemarkerB.center - sidemarkerA.center, sidemarkerA.direction);
                //var angle = Mathf.Abs(Vector2.Dot(sidemarkerA.direction, sidemarkerB.direction));
                //
                //if (angle < rightAngleError
                //    && projdistY > 0 && projdistY < stationWidthLength.y
                //    && Mathf.Abs(Mathf.Abs(projdistX) - stationWidthLength.x / 2) < sideMarkerPositioningError
                //    ) {
                //
                //    sideMarkers.Add(sidemarkerB);
                //}
            }


            //if (DEBUG_DrawLines) {
            //    for (int j = 0; j < sideMarkers.Count; j++) {
            //        DrawLine(sidemarkerA.center, sideMarkers[j].center, Color.yellow);
            //    }
            //}
            //
            //
            //if (sideMarkers.Count == 1 && firstMatch) {
            //    stationForward = (sideMarkers[0].direction * Mathf.Sign(Vector2.Dot(sideMarkers[0].direction, sideMarkerNormalA))).normalized;
            //
            //    Vector2 cornerSearchOrigin = Vector2.Dot(sideMarkers[0].direction, sideMarkerNormalA) > 0 ? sideMarkers[0].p1 : sideMarkers[0].p0;
            //
            //
            //    Vector2 cornerSearchNormal = new Vector2(sideMarkers[0].direction.y, -sideMarkers[0].direction.x);
            //
            //    bool rotateNormal = (cornerSearchOrigin + cornerSearchNormal * 0.1f - sidemarkerA.center).magnitude > (cornerSearchOrigin - sidemarkerA.center).magnitude;
            //    cornerSearchNormal = rotateNormal ? -cornerSearchNormal : cornerSearchNormal;
            //    Vector2 searchCorner = cornerSearchOrigin + cornerSearchNormal * stationWidthLength.x;
            //
            //
            //
            //    var sidesCenter = cornerSearchNormal * (stationWidthLength.x / 2) + (Vector2.Dot(sideMarkers[0].direction, sideMarkerNormalA) > 0 ? sideMarkers[0].p1 : sideMarkers[0].p0);
            //    stationCenter = (Vector2)Vector3.Project(sidemarkerA.center - sidesCenter, stationForward) + sidesCenter;
            //    
            //    if (corners.Count(val => (val - searchCorner).magnitude < cornerSearchError) > 0) {
            //        DrawLine(cornerSearchOrigin, searchCorner, Color.cyan);
            //    } else {
            //        DrawLine(cornerSearchOrigin, searchCorner, new Color(0,1,1,0.3f));
            //        continue; 
            //    }
            //} else if (sideMarkers.Count == 2) {
            //    if (Vector2.Distance(sideMarkers[0].center, sideMarkers[1].center) < 0.5f) {
            //        continue;
            //    }
            //
            //    var sidesCenter = (sideMarkers[0].center + sideMarkers[1].center) / 2;
            //    stationForward = (sideMarkers[0].direction * Mathf.Sign(Vector2.Dot(sideMarkers[0].direction, sideMarkerNormalA)) +
            //                      sideMarkers[1].direction * Mathf.Sign(Vector2.Dot(sideMarkers[1].direction, sideMarkerNormalA))).normalized;
            //    stationCenter = (Vector2)Vector3.Project(sidemarkerA.center - sidesCenter, stationForward) + sidesCenter;
            //
            //  
            //} else {
            //    continue;
            //}
        }
        return stations;
    }

    public void MergeSameLines(List<Line> lines) {
        for (int i = 0; i < lines.Count; i++) {
            var line1 = lines[i];
            for (int j = i + 1; j < lines.Count; j++) {
                var line2 = lines[j];

                if (Mathf.Abs(Vector2.Dot(line1.direction, line2.direction)) > 0.9f &&
                    (line1.center - line2.center).magnitude < 0.2f) {
                    if (Vector2.Dot(line1.direction, line2.direction) < 0) {
                        var p_ = line2.p0;
                        line2.p0 = line2.p1;
                        line2.p1 = p_;
                    }
                    line1.Merge(line2);
                    lines.RemoveAt(j);
                    j--;
                }
            }
        }
    }

    public void ExtractLines(List<Vector2> points, out List<Line> lines, out List<Vector2> corners) {
        lines = new List<Line>();
        corners = new List<Vector2>();
        int startIndex = 0;
        Vector2 lineDir = Vector2.zero;
        for (int i = 0; i < points.Count - 1; i++) {

            Vector2 currentDir = (points[i + 1] - points[i]).normalized;
            lineDir += currentDir;

            if (!((points[i] - points[i + 1]).magnitude > distanceCutoff) && Mathf.Abs(Vector2.Dot(currentDir, lineDir.normalized)) < lineBreakDot) {
                corners.Add((points[i] + points[i + 1]) / 2);
            }

            if ((points[i] - points[i + 1]).magnitude > distanceCutoff
                || (Mathf.Abs(Vector2.Dot(currentDir, lineDir.normalized)) < lineBreakDot)
                ) {

                int range = i - startIndex;
                if (range > lineMinPointCount) {
                    List<Vector2> linePoints = points.GetRange(startIndex, range);

                    Vector2 p0 = linePoints[0];
                    Vector2 p1 = linePoints[linePoints.Count - 1];

                    Vector2 c0 = new Vector2();
                    for (int j = 0; j < linePoints.Count / 2; j++) { c0 += linePoints[j]; }
                    c0 /= linePoints.Count / 2;

                    Vector2 c1 = new Vector2();
                    for (int j = linePoints.Count / 2; j < linePoints.Count; j++) { c1 += linePoints[j]; }
                    c1 /= linePoints.Count - (linePoints.Count / 2);



                    Vector2 c = (c0 + c1) / 2;
                    Vector2 d = (c1 - c0).normalized;
                    var startPoint = (Vector2)Vector3.Project(p0 - c, d) + c;
                    var endPoint = (Vector2)Vector3.Project(p1 - c, d) + c;

                    lines.Add(new Line(startPoint, endPoint, c, d, (endPoint - startPoint).magnitude));
                }
                startIndex = i + 1;
                lineDir = Vector2.zero;
            } else {

            }
        }
        //Connect brokenLines
        float sqrLineConnectDist = lineConnectDist * lineConnectDist;
        for (int i = 0; i < lines.Count - 1; i++) {
            var currentLine = lines[i];
            var nextLine = lines[i + 1];
            var dotP = Vector2.Dot(currentLine.direction, nextLine.direction);
            if (dotP >= lineBreakDot && Mathf.Abs(Vector2.Dot((nextLine.center - currentLine.center).normalized, currentLine.direction)) >= lineBreakDot &&
                Mathf.Abs(Vector2.Dot(nextLine.center - currentLine.center, new Vector2(-currentLine.direction.y, currentLine.direction.x))) < 0.02f) {
                if ((currentLine.p1 - nextLine.p0).sqrMagnitude < sqrLineConnectDist) {
                    lines[i] = new Line(currentLine.p0, nextLine.p1);
                    lines.RemoveAt(i + 1);
                    i--;
                }
            }
        }
    }











    #region debug
    [Header("Debug")]
    public bool DEBUG_DrawLines;
    public bool DEBUG_Search;
    public bool DEBUG_NewSearch;
    public bool DEBUG_SearchLines;

    public Vector2 DEBUG_StationWidthLength;
    public Vector2 DEBUG_SideMarkerMinMaxLength;
    public Vector2 DEBUG_BackMarkerMinMaxLength;
    public void Update() {
        if (DEBUG_DrawLines) {
            if (DEBUG_Search) {
                if (DEBUG_NewSearch) {
                    StartNewSearch(DEBUG_StationWidthLength, DEBUG_SideMarkerMinMaxLength, DEBUG_BackMarkerMinMaxLength);
                }
                TryFindClosestStation(AgvInterface.main.sensorFront.worldPoints,// FindObjectOfType<FollowUnityPath>().GetLaserDataFront(),
                                      AgvInterface.main.sensorBack.worldPoints,//FindObjectOfType<FollowUnityPath>().GetLaserDataBack(),
                                      new Vector2(transform.position.x, transform.position.z), Vector2.zero, 100000);
            }

            if (currentStation != null) {
                DrawStation(currentStation, Color.green);
            }

            if (DEBUG_SearchLines) {
                ExtractLines(AgvInterface.main.sensorBack.worldPoints, out var backLines, out var backCorners);
                
               
                DrawLines(backLines, Color.white);

            }
        }
    }

    [System.Diagnostics.Conditional("DEBUG")]
    void DrawStations(List<MobileStationTransform> stations, Color col) {
        if (DEBUG_DrawLines) {
            for (int i = 0; i < stations.Count; i++) {
                DrawStation(stations[i], col);
            }
        }
    }

    [System.Diagnostics.Conditional("DEBUG")]
    void DrawStation(MobileStationTransform station, Color col) {
        if (DEBUG_DrawLines) {
            var c0 = station.backCenter + station.right * stationWidthLength.x * 0.5f;
            var c1 = station.backCenter - station.right * stationWidthLength.x * 0.5f;
            var c2 = c0 + station.forward * stationWidthLength.y;
            var c3 = c1 + station.forward * stationWidthLength.y;
            DrawLine(c0, c1, col);
            DrawLine(c1, c3, col);
            DrawLine(c2, c3, col);
            DrawLine(c2, c0, col);
            DrawLine(station.backCenter, station.backCenter + station.forward * stationWidthLength.y, col);
        }
    }

    [System.Diagnostics.Conditional("DEBUG")]
    void DrawLine(Vector2 a, Vector2 b, Color col) {
        if (DEBUG_DrawLines) {
            Debug.DrawLine(new Vector3(a.x, 0, a.y),
                    new Vector3(b.x, 0, b.y), col);
        }
    }
    [System.Diagnostics.Conditional("DEBUG")]
    void DrawLines(List<Vector2> points, Color col) {
        if (DEBUG_DrawLines) {
            for (int j = 0; j < points.Count - 1; j++) {
                Debug.DrawLine(new Vector3(points[j].x, 0, points[j].y),
                               new Vector3(points[j + 1].x, 0, points[j + 1].y), col);
            }
        }
    }
    [System.Diagnostics.Conditional("DEBUG")]
    void DrawLines(List<Line> lines, Color col) {
        if (DEBUG_DrawLines) {
            for (int i = 0; i < lines.Count; i++) {
                DrawLine(lines[i].p0, lines[i].p1, col);
            }
        }
    }
    #endregion
}
/*
 * using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class StationDocking : MonoBehaviour
{
    public static StationDocking main;


    [Header("StationParams")]
    public Vector2 stationWidthLength;
    public Vector2 sideMarkerMinMaxLength;
    public Vector2 backMarkerMinMaxLength;
    [Header("Percistence")]
    [Range(1, 30)]
    public int markerBufferSize = 30;


    [Header("FeatureExtraction")]
    [Range(0, 1)]
    public float lineBreakDot = 0.95f;
    [Range(0, 0.5f)]
    public float lineConnectDist = 0.1f;
    [Range(2, 20)]
    public int lineMinPointCount = 10;
    [Range(0, 1)]
    public float distanceCutoff = 0.06f;
    [Range(0,1)]
    public float rightAngleError = 0.05f;
    [Range(0, 1)]
    public float sideMarkerPositioningError = 0.05f;
    [Range(0, 1)]
    public float cornerSearchError = 0.1f;

    [HideInInspector]
    public MobileStationTransform currentStation;


    public class MobileStationTransform {
        public Vector2 backCenter;
        public Vector2 forward;
        public Vector2 right;

        public MobileStationTransform(Vector2 center, Vector2 forward, Vector2 right) {
            this.backCenter = center;
            this.forward = forward;
            this.right = right;
        }
    }


    public class Line {
        public Vector2 p0;
        public Vector2 p1;
        public Vector2 center;
        public Vector2 direction;
        public float length;
        public Line(Vector2 p0, Vector2 p1) {
            this.p0 = p0;
            this.p1 = p1;
            center = (p0 + p1) / 2;
            direction = (p1 - p0).normalized;
            length = (p1 - p0).magnitude;
        }

        public Line(Vector2 p0, Vector2 p1, Vector2 center, Vector2 direction, float length) {
            this.p0 = p0;
            this.p1 = p1;
            this.center = center;
            this.direction = direction;
            this.length = length;
        }

        public void Merge(Line other) {
            p0 = (p0 + other.p0) / 2;
            p1 = (p1 + other.p1) / 2;
            center = (center + other.center) / 2;
            direction = (p1 - p0).normalized;
            length = (p1 - p0).magnitude;
        }

        public Line Clone() {
            return new Line(p0, p1, center, direction, length);
        }
    }


    private void Awake() {
        main = this;
    }


    List<List<Line>> potentialBackMarkersBuffer = new List<List<Line>>();
    List<List<Line>> potentialSideMarkersBuffer = new List<List<Line>>();

    public void StartNewSearch(Vector2 stationWidthLength, Vector2 sideMarkerMinMaxLength, Vector2 backMarkerMinMaxLength) {
        this.stationWidthLength = stationWidthLength;
        this.sideMarkerMinMaxLength = sideMarkerMinMaxLength;
        this.backMarkerMinMaxLength = backMarkerMinMaxLength;
        potentialBackMarkersBuffer.Clear();
        potentialSideMarkersBuffer.Clear();
        currentStation = null;
    }




    public bool TryFindClosestStation(List<Vector2> newLaserPointsFront, List<Vector2> newLaserPointsBack, Vector2 origin, Vector2 filterCenter, float filterRadius) {

        if(currentStation != null) {
            float filterSqrRadius = Mathf.Pow(Mathf.Max(stationWidthLength.x, stationWidthLength.y) * 1.5f,2);
            filterCenter = currentStation.backCenter + currentStation.forward * stationWidthLength.y * 0.5f;
            newLaserPointsFront = newLaserPointsFront.Where(val => (val - filterCenter).sqrMagnitude < filterSqrRadius).ToList();
            newLaserPointsBack = newLaserPointsBack.Where(val => (val - filterCenter).sqrMagnitude < filterSqrRadius).ToList();
        } else {
            float filterSqrRadius = filterRadius * filterRadius;
            newLaserPointsFront = newLaserPointsFront.Where(val => (val - filterCenter).sqrMagnitude < filterSqrRadius).ToList();
            newLaserPointsBack = newLaserPointsBack.Where(val => (val - filterCenter).sqrMagnitude < filterSqrRadius).ToList();
        }

        DrawLines(newLaserPointsFront, Color.gray);
        DrawLines(newLaserPointsBack, Color.gray);

        ExtractLines(newLaserPointsFront, out var frontLines, out var frontCorners);
        ExtractLines(newLaserPointsBack, out var backLines, out var backCorners);
        var lines = frontLines.Concat(backLines).ToList();
        var corners = frontCorners.Concat(backCorners).ToList();
        DrawLines(lines, Color.white);


        var potentialBackMarkers = lines.Where(val => val.length > backMarkerMinMaxLength.x && val.length < backMarkerMinMaxLength.y).Where(val => Mathf.Abs(Vector2.Dot(val.direction.normalized, (val.center - origin).normalized)) < 0.5f).ToList();
        var potentialSideMarkers = lines.Where(val => val.length > sideMarkerMinMaxLength.x && val.length < sideMarkerMinMaxLength.y).Where(val => Mathf.Abs(Vector2.Dot(val.direction.normalized, (val.center - origin).normalized)) > 0.5f).ToList();
        
        potentialBackMarkersBuffer.Add(potentialBackMarkers);
        potentialSideMarkersBuffer.Add(potentialSideMarkers);

        if (potentialBackMarkersBuffer.Count > markerBufferSize) {
            potentialBackMarkersBuffer.RemoveRange(0, potentialBackMarkersBuffer.Count - markerBufferSize);
        }
        if (potentialSideMarkersBuffer.Count > markerBufferSize) {
            potentialSideMarkersBuffer.RemoveRange(0, potentialSideMarkersBuffer.Count - markerBufferSize);
        }

        potentialBackMarkers = potentialBackMarkersBuffer.SelectMany(l => l.Select(val => val.Clone())).ToList();
        potentialSideMarkers = potentialSideMarkersBuffer.SelectMany(l => l.Select(val => val.Clone())).ToList();

        MergeSameLines(potentialBackMarkers);
        MergeSameLines(potentialSideMarkers);

        

        DrawLines(potentialBackMarkers, Color.blue);
        DrawLines(potentialSideMarkers, Color.red);
        


        if (DEBUG_DrawLines) {
            for (int i = 0; i < potentialBackMarkers.Count; i++) {
                DrawLine(potentialBackMarkers[i].p0, potentialBackMarkers[i].p1, new Color(0, 0, 1, 1f));
            }
            for (int i = 0; i < potentialSideMarkers.Count; i++) {
                DrawLine(potentialSideMarkers[i].p0, potentialSideMarkers[i].p1, new Color(1, 0, 0, 1f));
            }
        }

        var stations = MatchMobileStations(potentialBackMarkers, potentialSideMarkers, corners, origin, currentStation == null);
        if (stations.Count > 0) {
            if (currentStation != null) {
                var _closestStation = currentStation;
                var filteredStations = stations.Where(val => (val.backCenter - _closestStation.backCenter).magnitude < 0.5f && Vector2.Dot(val.forward, _closestStation.forward) > 0.7f).ToList();

                if (filteredStations.Count > 0) {
                    currentStation = stations.OrderBy(val => (val.backCenter - _closestStation.backCenter).magnitude).First();
                }
            } else {
                currentStation = stations.OrderBy(val => (val.backCenter + val.forward - origin).magnitude).First();
            }

            DrawStations(stations, new Color(0, 1, 0, 0.3f));
            
            return true;
        } else {
            return false;
        }
    }


    public List<MobileStationTransform> MatchMobileStations(List<Line> potentialBackMarkers, List<Line> potentialSideMarkers, List<Vector2> corners, Vector2 origin, bool firstMatch) {
        var stations = new List<MobileStationTransform>();
        for (int i = 0; i < potentialBackMarkers.Count; i++) {
            var backMarker = potentialBackMarkers[i];
            var backMarkerNormal = ((Vector2)Vector3.Cross(backMarker.direction, new Vector3(0, 0, -1))).normalized;

            backMarkerNormal *= Mathf.Sign(Vector2.Dot(backMarkerNormal, origin - backMarker.center));
            var sideMarkers = new List<Line>();
            for (int j = 0; j < potentialSideMarkers.Count; j++) {
                var sideMarker = potentialSideMarkers[j];

                var projdistY = Vector2.Dot(sideMarker.center - backMarker.center, backMarkerNormal);
                var projdistX = Vector2.Dot(sideMarker.center - backMarker.center, backMarker.direction);
                var angle = Mathf.Abs(Vector2.Dot(backMarker.direction, sideMarker.direction));

                if (angle < rightAngleError
                    && projdistY > 0 && projdistY < stationWidthLength.y
                    && Mathf.Abs(Mathf.Abs(projdistX) - stationWidthLength.x / 2) < sideMarkerPositioningError
                    ) {

                    sideMarkers.Add(sideMarker);
                }
            }
            Vector2 stationCenter;
            Vector2 stationForward;

            if (DEBUG_DrawLines) {
                for (int j = 0; j < sideMarkers.Count; j++) {
                    DrawLine(backMarker.center, sideMarkers[j].center, Color.yellow);
                }
            }


            if (sideMarkers.Count == 1 && firstMatch) {
                stationForward = (sideMarkers[0].direction * Mathf.Sign(Vector2.Dot(sideMarkers[0].direction, backMarkerNormal))).normalized;

                Vector2 cornerSearchOrigin = Vector2.Dot(sideMarkers[0].direction, backMarkerNormal) > 0 ? sideMarkers[0].p1 : sideMarkers[0].p0;


                Vector2 cornerSearchNormal = new Vector2(sideMarkers[0].direction.y, -sideMarkers[0].direction.x);

                bool rotateNormal = (cornerSearchOrigin + cornerSearchNormal * 0.1f - backMarker.center).magnitude > (cornerSearchOrigin - backMarker.center).magnitude;
                cornerSearchNormal = rotateNormal ? -cornerSearchNormal : cornerSearchNormal;
                Vector2 searchCorner = cornerSearchOrigin + cornerSearchNormal * stationWidthLength.x;



                var sidesCenter = cornerSearchNormal * (stationWidthLength.x / 2) + (Vector2.Dot(sideMarkers[0].direction, backMarkerNormal) > 0 ? sideMarkers[0].p1 : sideMarkers[0].p0);
                stationCenter = (Vector2)Vector3.Project(backMarker.center - sidesCenter, stationForward) + sidesCenter;
                
                if (corners.Count(val => (val - searchCorner).magnitude < cornerSearchError) > 0) {
                    DrawLine(cornerSearchOrigin, searchCorner, Color.cyan);
                } else {
                    DrawLine(cornerSearchOrigin, searchCorner, new Color(0,1,1,0.3f));
                    continue; 
                }
            } else if (sideMarkers.Count == 2) {
                if (Vector2.Distance(sideMarkers[0].center, sideMarkers[1].center) < 0.5f) {
                    continue;
                }

                var sidesCenter = (sideMarkers[0].center + sideMarkers[1].center) / 2;
                stationForward = (sideMarkers[0].direction * Mathf.Sign(Vector2.Dot(sideMarkers[0].direction, backMarkerNormal)) +
                                  sideMarkers[1].direction * Mathf.Sign(Vector2.Dot(sideMarkers[1].direction, backMarkerNormal))).normalized;
                stationCenter = (Vector2)Vector3.Project(backMarker.center - sidesCenter, stationForward) + sidesCenter;

              
            } else {
                continue;
            }
            stations.Add(new MobileStationTransform(stationCenter, stationForward, ((Vector2)Vector3.Cross(stationForward, new Vector3(0, 0, 1))).normalized));
        }
        return stations;
    }

    public void MergeSameLines(List<Line> lines) {
        for (int i = 0; i < lines.Count; i++) {
            var line1 = lines[i];
            for (int j = i + 1; j < lines.Count; j++) {
                var line2 = lines[j];

                if (Mathf.Abs(Vector2.Dot(line1.direction, line2.direction)) > 0.9f &&
                    (line1.center - line2.center).magnitude < 0.2f) {
                    if (Vector2.Dot(line1.direction, line2.direction) < 0) {
                        var p_ = line2.p0;
                        line2.p0 = line2.p1;
                        line2.p1 = p_;
                    }
                    line1.Merge(line2);
                    lines.RemoveAt(j);
                    j--;
                }
            }
        }
    }

    public void ExtractLines(List<Vector2> points, out List<Line> lines, out List<Vector2> corners) {
        lines = new List<Line>();
        corners = new List<Vector2>();
        int startIndex = 0;
        Vector2 lineDir = Vector2.zero;
        for (int i = 0; i < points.Count - 1; i++) {

            Vector2 currentDir = (points[i + 1] - points[i]).normalized;
            lineDir += currentDir;

            if (!((points[i] - points[i + 1]).magnitude > distanceCutoff) && Mathf.Abs(Vector2.Dot(currentDir, lineDir.normalized)) < lineBreakDot) {
                corners.Add((points[i] + points[i + 1]) / 2);
            }

            if ((points[i] - points[i + 1]).magnitude > distanceCutoff 
                || (Mathf.Abs(Vector2.Dot(currentDir, lineDir.normalized)) < lineBreakDot)
                ) {

                int range = i - startIndex;
                if (range > lineMinPointCount) {
                    List<Vector2> linePoints = points.GetRange(startIndex, range);

                    Vector2 p0 = linePoints[0];
                    Vector2 p1 = linePoints[linePoints.Count - 1];

                    Vector2 c0 = new Vector2();
                    for (int j = 0; j < linePoints.Count / 2; j++) { c0 += linePoints[j]; }
                    c0 /= linePoints.Count / 2;

                    Vector2 c1 = new Vector2();
                    for (int j = linePoints.Count / 2; j < linePoints.Count; j++) { c1 += linePoints[j]; }
                    c1 /= linePoints.Count - (linePoints.Count / 2);



                    Vector2 c = (c0 + c1) / 2;
                    Vector2 d = (c1 - c0).normalized;
                    var startPoint = (Vector2)Vector3.Project(p0 - c, d) + c;
                    var endPoint = (Vector2)Vector3.Project(p1 - c, d) + c;

                    lines.Add(new Line(startPoint, endPoint, c, d, (endPoint - startPoint).magnitude));
                }
                startIndex = i + 1;
                lineDir = Vector2.zero;
            } else {

            }
        }
        //Connect brokenLines
        float sqrLineConnectDist = lineConnectDist * lineConnectDist;
        for (int i = 0; i < lines.Count - 1; i++) {
            var currentLine = lines[i];
            var nextLine = lines[i + 1];
            var dotP = Vector2.Dot(currentLine.direction, nextLine.direction);
            if (dotP >= lineBreakDot && Mathf.Abs(Vector2.Dot((nextLine.center - currentLine.center).normalized, currentLine.direction)) >= lineBreakDot &&
                Mathf.Abs(Vector2.Dot(nextLine.center - currentLine.center, new Vector2(-currentLine.direction.y, currentLine.direction.x))) < 0.02f) {
                if ((currentLine.p1 - nextLine.p0).sqrMagnitude < sqrLineConnectDist) {
                    lines[i] = new Line(currentLine.p0, nextLine.p1);
                    lines.RemoveAt(i + 1);
                    i--;
                }
            }
        }
    }











    #region debug
    [Header("Debug")]
    public bool DEBUG_DrawLines;
    public bool DEBUG_Search;
    public bool DEBUG_NewSearch;
   
    public Vector2 DEBUG_StationWidthLength;
    public Vector2 DEBUG_SideMarkerMinMaxLength;
    public Vector2 DEBUG_BackMarkerMinMaxLength;
    public void Update() {
        if (DEBUG_DrawLines) {
            if (DEBUG_Search) {
                if (DEBUG_NewSearch) {
                    StartNewSearch(DEBUG_StationWidthLength, DEBUG_SideMarkerMinMaxLength, DEBUG_BackMarkerMinMaxLength);
                }
                TryFindClosestStation(FindObjectOfType<FollowUnityPath>().listLaserPoints.ToList(),
                                      FindObjectOfType<FollowUnityPath>().listLaserPointsBack.ToList(), 
                                      new Vector2(transform.position.x, transform.position.z), Vector2.zero, 100000);
            }

            if (currentStation != null) {
                DrawStation(currentStation, Color.green);
            }
        }
    }

    [System.Diagnostics.Conditional("DEBUG")]
    void DrawStations(List<MobileStationTransform> stations, Color col) {
        if (DEBUG_DrawLines) {
            for (int i = 0; i < stations.Count; i++) {
                DrawStation(stations[i], col);
            }
        }
    }

    [System.Diagnostics.Conditional("DEBUG")]
    void DrawStation(MobileStationTransform station, Color col) {
        if (DEBUG_DrawLines) {
            var c0 = station.backCenter + station.right * stationWidthLength.x * 0.5f;
            var c1 = station.backCenter - station.right * stationWidthLength.x * 0.5f;
            var c2 = c0 + station.forward * stationWidthLength.y;
            var c3 = c1 + station.forward * stationWidthLength.y;
            DrawLine(c0, c1, col);
            DrawLine(c1, c3, col);
            DrawLine(c2, c3, col);
            DrawLine(c2, c0, col);
            DrawLine(station.backCenter, station.backCenter + station.forward * stationWidthLength.y, col);
        }
    }

    [System.Diagnostics.Conditional("DEBUG")]
    void DrawLine(Vector2 a, Vector2 b, Color col) {
        if (DEBUG_DrawLines) {
            Debug.DrawLine(new Vector3(a.x, 0, a.y),
                    new Vector3(b.x, 0, b.y), col);
        }
    }
    [System.Diagnostics.Conditional("DEBUG")]
    void DrawLines(List<Vector2> points, Color col) {
        if (DEBUG_DrawLines) {
            for (int j = 0; j < points.Count - 1; j++) {
                Debug.DrawLine(new Vector3(points[j].x, 0, points[j].y),
                               new Vector3(points[j + 1].x, 0, points[j + 1].y), col);
            }
        }
    }
    [System.Diagnostics.Conditional("DEBUG")]
    void DrawLines(List<Line> lines, Color col) {
        if (DEBUG_DrawLines) {
            for (int i = 0; i < lines.Count; i++) {
                DrawLine(lines[i].p0, lines[i].p1, col);
            }
        }
    }
    #endregion
}*/