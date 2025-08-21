using Navigation;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
[System.Serializable]
public class DebugDockingLine {
    public List<Vector3> points;
    public Color col;
}
public class DebugDocking : MonoBehaviour
{
    public Vector3 robotPos;
    public Vector3 followPoint;
    public Vector3 followPointTarget;
    public Vector3 station0;
    public Vector3 station1;
    public Transform frontLaserTransform;
    public Transform backLaserTransform;
    public List<DebugDockingLine> debugLines = new List<DebugDockingLine>();

    public void ClearLines() {
        debugLines.Clear();
    }
    public void AddLines(List<Vector3> points, Color col) {
        debugLines.Add(new DebugDockingLine() { points = points, col = col });
    }
    // Start is called before the first frame update
    void OnEnable()
    {
        var followPath = FindObjectOfType<FollowUnityPath>();
        followPath.ChangeSafetyFiled(false, false);

    }
    public Mesh debugSphereMesh;
    public Material debugMat;
    [Range(0, 1)]
    public float maskDistance;
    [Range(1, 10)]
    public int pointBufferSize;

    [Range(1, 30)]
    public int lineBufferSize;

    public float backMarkerMinLength = 0.23f;
    public float backMarkerMaxLength = 0.26f;
    public float sideMarkerMinLength = 0.49f;
    public float sideMarkerMaxLength = 1.1f;

    [Range(0, 0.5f)]
    public float angleError = 0.1f;
    // Update is called once per frame

    List<List<Vector2>> backPointsBuffer = new List<List<Vector2>>();
    List<List<Vector2>> frontPointsBuffer = new List<List<Vector2>>();

    public class MarkerLine {
        public Vector2 start;
        public Vector2 end;
        public Vector2 center;
        public Vector2 normal;
        public Vector2 direction;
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

    public class MobileStationTransform {
        public Vector2 center;
        public Vector2 forward;
        public Vector2 right;

        public MobileStationTransform(Vector2 center, Vector2 forward, Vector2 right) {
            this.center = center;
            this.forward = forward;
            this.right = right;
        }
    }
    public bool DEBUG_DrawLines;

    List<List<Line>> potentialBackMarkersBuffer = new List<List<Line>>();
    List<List<Line>> potentialSideMarkersBuffer = new List<List<Line>>();

    MobileStationTransform closestStation = null;

    public bool update;


    public bool debugVel;
    [Range(-0.2f,0.2f)]
    public float linearVel;
    //[Range(-0.1f,0.1f)]
    public float angularVel;
    void Update()
    {

        if (debugVel) {
           // DriveConnection.main.PublishVelocity(new Vector3(linearVel,0,0), new Vector3(0,0, angularVel), 0.0f, true, true);
            AgvInterface.main.differentialDrive.SetTargetVelocity(linearVel, angularVel);
        }

        DrawCross(robotPos, Color.red);
        DrawCross(followPoint, Color.yellow);
        DrawCross(followPointTarget, Color.blue);
        if (!update) {
            return;

        }
        Debug.DrawLine(station0, station1, Color.green);

        for (int i = 0; i < debugLines.Count; i++) {
            var currentLines = debugLines[i];
            for (int j = 0; j < currentLines.points.Count -1; j++) {
                DrawLine3D(currentLines.points[j], currentLines.points[j + 1], currentLines.col);
            }
        }
        var followPath = FindObjectOfType<FollowUnityPath>();
        
        Vector2 robotPosition = NavigationAgent.main.state.position;
        Vector2 robotForward = NavigationAgent.main.state.forward;

        
        DrawLine(AgvInterface.main.sensorFront.worldPoints, Color.gray);
        DrawLine(AgvInterface.main.sensorBack.worldPoints, Color.gray);

        frontPointsBuffer.Add(AgvInterface.main.sensorFront.worldPoints);
        if (frontPointsBuffer.Count > pointBufferSize) {
            frontPointsBuffer.RemoveRange(0, frontPointsBuffer.Count - pointBufferSize);
        }
        Vector2 frontLaserOrigin = new Vector2(frontLaserTransform.position.x, frontLaserTransform.position.z);
        Vector2 backLaserOrigin = new Vector2(backLaserTransform.position.x, backLaserTransform.position.z);
        var mergedPointsFront =  frontPointsBuffer.SelectMany(val => val).OrderBy(val => Vector2.SignedAngle(val - new Vector2(frontLaserTransform.position.x, frontLaserTransform.position.z), -robotForward)).ToList();


        backPointsBuffer.Add(AgvInterface.main.sensorBack.worldPoints);
        if (backPointsBuffer.Count > pointBufferSize) {
            backPointsBuffer.RemoveRange(0, backPointsBuffer.Count  - pointBufferSize);
        }
        var mergedPointsBack = backPointsBuffer.SelectMany(val => val).OrderBy(val => Vector2.SignedAngle(val - new Vector2(backLaserTransform.position.x, backLaserTransform.position.z), robotForward)).ToList();


        for (int j = 0; j < mergedPointsBack.Count; j++) {
            Graphics.DrawMesh(debugSphereMesh, Matrix4x4.TRS(new Vector3(mergedPointsBack[j].x, 0, mergedPointsBack[j].y), Quaternion.identity, Vector3.one * 0.01f), debugMat, 0);
        }

        closestStation = null;
        //TODO Clear buffers on detecting new station => will be managed via new instance
        //TODO Filtering of initial points
        bool foundStation = TryFindClosestStation(mergedPointsFront, mergedPointsBack, frontLaserOrigin, backLaserOrigin, robotPosition, ref closestStation);
        //if (foundStation) {
        //    transform.position = new Vector3(closestStation.center.x, 0, closestStation.center.y);
        //    transform.forward = new Vector3(closestStation.forward.x, 0, closestStation.forward.y);
        //}
        

        //var laserPoints = followPath.listLaserPointsBack.Select(val => val - laserPose).ToList();
       
        //for (int j = 0; j < laserPoints.Count - 1; j++) {
        //    Debug.DrawLine(new Vector3(laserPoints[j].x, 0, laserPoints[j].y),
        //        new Vector3(laserPoints[j +1].x, 0, laserPoints[j +1].y), Color.green);
        //}
        /*
        List<Vector2> distances = new List<Vector2>();
        for (int i = 0; i < laserPoints.Count; i++) {
            distances.Add((laserPoints[i] - laserPoints[(i + 1) % (laserPoints.Count - 1)]));
        }
        var lines = new List<List<Vector2>>();
        var currentLine = new List<Vector2>();
        for (int i = 0; i < laserPoints.Count; i++) {
            if(distances[i].magnitude > maskDistance) {

                if (currentLine.Count > 1) {
                currentLine.Add(laserPoints[i]);
                    lines.Add(currentLine);
                }
                currentLine = new List<Vector2>();
            } else {
                currentLine.Add(laserPoints[i]);
            }

        }

        List<MarkerLine> potentialBackBoards = new List<MarkerLine>();
        List<MarkerLine> potentialSideBoards = new List<MarkerLine>();

        for (int i = 0; i < lines.Count; i++) {
            currentLine = lines[i];
            Vector2 lineCenter = new Vector2();
            for (int j = 0; j < currentLine.Count; j++) {
                lineCenter += currentLine[j];
            }
            lineCenter /= currentLine.Count;
            Vector2 averageDir = new Vector2();


            for (int j = 0; j < currentLine.Count -1; j++) {
                averageDir += (currentLine[j] - currentLine[j + 1]);
            }
            averageDir = averageDir.normalized;

            Vector2 lineCenter1 = new Vector2();
            for (int j = 0; j < currentLine.Count /2; j++) {
                lineCenter1 += currentLine[j] - lineCenter;
            }

            Vector2 lineCenter2 = new Vector2();
            for (int j = currentLine.Count / 2; j < currentLine.Count; j++) {
                lineCenter2 += currentLine[j] - lineCenter;
            }
            averageDir = (lineCenter2 - lineCenter1).normalized;


            var startPoint = (Vector2)Vector3.Project(currentLine[0] - lineCenter, averageDir) + lineCenter + laserPose;
            var endPoint = (Vector2)Vector3.Project(currentLine[currentLine.Count - 1] - lineCenter, averageDir) + lineCenter + laserPose;
            
            if(Mathf.Abs((startPoint - endPoint).magnitude - 0.25f) < backMarkerError) {
                Vector2 a = lineCenter + laserPose;
                
                //Debug.DrawRay(new Vector3(a.x, 0, a.y) + new Vector3(a.x, 0, a.y).normalized * 0.01f, new Vector3(averageDir.x, 0, averageDir.y) * 0.125f, Color.green);
                //Potential Candidate For back marker
                Debug.DrawLine(new Vector3(startPoint.x, 0, startPoint.y), new Vector3(endPoint.x, 0, endPoint.y), Color.blue);
                potentialBackBoards.Add(new MarkerLine() { start = startPoint, end = endPoint, center = lineCenter + laserPose, direction = averageDir });
                //DrawLine(laserPoints.Where(val => Vector2.Dot(val- lineCenter, lineCenter.normalized) < 0 
                //                               && Vector2.Dot(val - lineCenter, lineCenter.normalized) > -1
                //                               && Mathf.Abs(Vector2.Dot(val - lineCenter, averageDir.normalized)) < 0.5f).ToList(), Color.black, laserPose);
            }

            if (Mathf.Abs((startPoint - endPoint).magnitude - 0.6f) < sideMarkerError) {
                Vector2 a = lineCenter + laserPose;
                potentialSideBoards.Add(new MarkerLine() { start = startPoint, end = endPoint, center = lineCenter + laserPose, direction = averageDir });

                //Debug.DrawRay(new Vector3(a.x, 0, a.y) + new Vector3(a.x, 0, a.y).normalized * 0.01f, new Vector3(averageDir.x, 0, averageDir.y) * 0.3f, Color.green);
                //Potential Candidate For back marker
                Debug.DrawLine(new Vector3(startPoint.x, 0, startPoint.y), new Vector3(endPoint.x, 0, endPoint.y), Color.red);
            }

            

            //Debug.DrawRay(new Vector3(lineCenter.x + laserPose.x, 0, lineCenter.y + laserPose.y), new Vector3(averageDir.x, 0, averageDir.y), Color.cyan);

        }

        for (int i = 0; i < potentialBackBoards.Count; i++) {
            var currentBack = potentialBackBoards[i];
            var currentBackNormal = ((Vector2)Vector3.Cross(currentBack.direction, new Vector3(0, 0, 1))).normalized;
            for (int j = 0; j < potentialSideBoards.Count; j++) {
                var currentSide = potentialSideBoards[j];

                var projdistY = Vector2.Dot(currentSide.center - currentBack.center, currentBackNormal);
                var projdistX = Vector2.Dot(currentSide.center - currentBack.center, currentBack.direction);
                if (Mathf.Abs(Vector2.Dot(currentBack.direction, currentSide.direction)) < angleError
                    && projdistY > 0 && projdistY < 1 
                    && Mathf.Abs(projdistX) < 0.5f
                    ) {
                    DrawLine(currentBack.start, currentBack.end, Color.green, Vector3.zero);
                    DrawLine(currentSide.start, currentSide.end, Color.green, Vector3.zero);

                }


            }

        }
        //for (int i = 0; i < lines.Count; i++) {
        //    DrawLine(lines[i], Color.green, laserPose);
        //}
        */
    }

    public List<Vector2> FilterPoints(List<Vector2> points, Vector2 center, Vector2 halfExtendX, Vector2 halfExtendY) {
        return points.Where(val => Mathf.Abs(Vector2.Dot(val - center, halfExtendX)) < 1f &&
                                   Mathf.Abs(Vector2.Dot(val - center, halfExtendY)) < 1f).ToList();
    }
    [Range(0,0.5f)]
    public float lineConnectDist = 0.1f;
  public void ClearBuffers() {
        frontPointsBuffer.Clear();
        backPointsBuffer.Clear();

        potentialBackMarkersBuffer.Clear();
        potentialSideMarkersBuffer.Clear();

    }
    public bool TryFindClosestStation(List<Vector2> newLaserPointsFront, List<Vector2> newLaserPointsBack,
        Vector2 frontLaserOrigin, Vector2 backLaserOrigin,
                                      Vector2 origin, ref MobileStationTransform closestStation) {

        //Filter points
        //if (closestStation != null) {
        //    var _closestStation = closestStation;
        //    newLaserPointsFront = FilterPoints(newLaserPointsFront, 
        //                                       closestStation.center + closestStation.forward * 0.5f,
        //                                       closestStation.forward ,
        //                                       closestStation.right );
        //    newLaserPointsBack = FilterPoints(newLaserPointsBack,
        //                                      closestStation.center + closestStation.forward * 0.5f,
        //                                      closestStation.forward,
        //                                      closestStation.right);
        //}
        List<Vector2> corners = new List<Vector2>();
        var lines =  ExtractLines(newLaserPointsFront, frontLaserOrigin, corners).Concat(ExtractLines(newLaserPointsBack, backLaserOrigin, corners)).ToList();//ExtractLines(newLaserPointsBack);//
        if (DEBUG_DrawLines) {
            for (int i = 0; i < lines.Count; i++) {
                DrawLine(lines[i].p0, lines[i].p1, Color.white);
            }
        }

       

        var potentialBackMarkers = lines.Where(val => val.length > backMarkerMinLength && val.length < backMarkerMaxLength).ToList();
        var potentialSideMarkers = lines.Where(val => val.length > sideMarkerMinLength && val.length < sideMarkerMaxLength).ToList();
        for (int i = 0; i < potentialSideMarkers.Count; i++) {

        }
        potentialBackMarkersBuffer.Add(potentialBackMarkers);
        potentialSideMarkersBuffer.Add(potentialSideMarkers);

        if(potentialBackMarkersBuffer.Count > lineBufferSize) {
            potentialBackMarkersBuffer.RemoveRange(0, potentialBackMarkersBuffer.Count - lineBufferSize);
        }
        if (potentialSideMarkersBuffer.Count > lineBufferSize) {
            potentialSideMarkersBuffer.RemoveRange(0, potentialSideMarkersBuffer.Count - lineBufferSize);
        }

        potentialBackMarkers = potentialBackMarkersBuffer.SelectMany(l => l.Select(val => val.Clone())).ToList();
        potentialSideMarkers = potentialSideMarkersBuffer.SelectMany(l => l.Select(val => val.Clone())).ToList();

        MergeSameLines(potentialBackMarkers);
        MergeSameLines(potentialSideMarkers);

        if (DEBUG_DrawLines) {
            for (int i = 0; i < potentialBackMarkers.Count; i++) {
                DrawLine(potentialBackMarkers[i].p0, potentialBackMarkers[i].p1, new Color(0, 0, 1, 1f));
            }
            for (int i = 0; i < potentialSideMarkers.Count; i++) {
                DrawLine(potentialSideMarkers[i].p0, potentialSideMarkers[i].p1, new Color(1, 0, 0, 1f));
            }
        }

        var stations = MatchMobileStations(potentialBackMarkers, potentialSideMarkers, corners, origin, closestStation == null);
        if(stations.Count > 0) {
            if(closestStation != null) {
                var _closestStation = closestStation;
                var filteredStations = stations.Where(val => (val.center - _closestStation.center).magnitude < 0.5f && Vector2.Dot(val.forward, _closestStation.forward) > 0.7f).ToList();
               
                if(filteredStations.Count > 0) {
                    closestStation = stations.OrderBy(val => (val.center - _closestStation.center).magnitude).First();
                }

            } else {
                closestStation = stations.OrderBy(val => (val.center + val.forward - origin).magnitude).First();
            }

            if (DEBUG_DrawLines) {
                for (int i = 0; i < stations.Count; i++) {
                    DrawLine(stations[i].center, stations[i].center + stations[i].forward, Color.green);
                    DrawLine(stations[i].center + stations[i].forward / 2 - stations[i].right * 0.375f, 
                             stations[i].center + stations[i].forward / 2 + stations[i].right * 0.375f, Color.green);
                }
            }
            transform.position = new Vector3(closestStation.center.x, 0, closestStation.center.y);
            transform.forward = new Vector3(closestStation.forward.x, 0, closestStation.forward.y);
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
                //DrawLine(backMarker.center, backMarker.center + backMarkerNormal, Color.magenta);
                if (angle < angleError
                    && projdistY > 0  && projdistY < 0.75f
                    && Mathf.Abs(projdistX) > 0.3f && Mathf.Abs(projdistX) < 0.4f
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

            //TODO if more than 2 lines are from different lasers and need to be merged
            if (sideMarkers.Count == 1 && firstMatch) {
                stationForward = (sideMarkers[0].direction * Mathf.Sign(Vector2.Dot(sideMarkers[0].direction, backMarkerNormal))).normalized;

                Vector2 cornerSearchOrigin = Vector2.Dot(sideMarkers[0].direction, backMarkerNormal) > 0 ? sideMarkers[0].p1 : sideMarkers[0].p0;


                Vector2 cornerSearchNormal = new Vector2(sideMarkers[0].direction.y, -sideMarkers[0].direction.x);

                bool rotateNormal = (cornerSearchOrigin + cornerSearchNormal * 0.1f - backMarker.center).magnitude > (cornerSearchOrigin - backMarker.center).magnitude;
                cornerSearchNormal = rotateNormal ? -cornerSearchNormal : cornerSearchNormal;
                Vector2 verifyCorner = cornerSearchOrigin + cornerSearchNormal * 0.65f;



                var sidesCenter = cornerSearchNormal * 0.32f + (Vector2.Dot(sideMarkers[0].direction, backMarkerNormal) > 0 ? sideMarkers[0].p1 : sideMarkers[0].p0);
                stationCenter = (Vector2)Vector3.Project(backMarker.center - sidesCenter, stationForward) + sidesCenter;
                if(corners.Count(val => (val - verifyCorner).magnitude < 0.1f) > 0){
                    DrawLine(verifyCorner, cornerSearchOrigin, Color.cyan);


                } else { continue; }
            } else if (sideMarkers.Count == 2) {
                if (Vector2.Distance(sideMarkers[0].center, sideMarkers[1].center) < 0.5f) {
                    continue;
                }

                var sidesCenter = (sideMarkers[0].center + sideMarkers[1].center) / 2;
                stationForward = (sideMarkers[0].direction * Mathf.Sign(Vector2.Dot(sideMarkers[0].direction, backMarkerNormal)) +
                                  sideMarkers[1].direction * Mathf.Sign(Vector2.Dot(sideMarkers[1].direction, backMarkerNormal))).normalized;
                stationCenter = (Vector2)Vector3.Project(backMarker.center - sidesCenter, stationForward) + sidesCenter;

                //} else if(sideMarkers.Count == 1) {
                //    stationCenter = backMarker.center;
                //    stationForward = (Mathf.Sign(Vector2.Dot(sideMarkers[0].direction, backMarkerNormal)) * sideMarkers[0].direction).normalized;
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
                
                if(Mathf.Abs(Vector2.Dot(line1.direction, line2.direction)) > 0.9f &&
                    (line1.center - line2.center).magnitude <  0.2f) {
                    if(Vector2.Dot(line1.direction, line2.direction) < 0) {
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
    [Range(0,1)]
    public float lineBreakDot = 0.2f;
    public List<Line> ExtractLines(List<Vector2> points, Vector2 origin, List<Vector2> corners) {
         var lines = new List<Line>();
        int startIndex = 0;
        Vector2 lineDir = Vector2.zero;
        for (int i = 0; i < points.Count -1; i++) {

            Vector2 currentDir = (points[i + 1] - points[i]).normalized;
            lineDir += currentDir;

            if (!((points[i] - points[i + 1]).magnitude > maskDistance) && Mathf.Abs(Vector2.Dot(currentDir, lineDir.normalized)) < lineBreakDot) {
                DrawLine((points[i] + points[i + 1]) / 2 - new Vector2(-currentDir.y, currentDir.x) * 0.02f, (points[i] + points[i + 1]) / 2 + new Vector2(-currentDir.y, currentDir.x) * 0.02f, Color.red);
                corners.Add( (points[i] + points[i + 1]) / 2);
            }

            if ((points[i] - points[i + 1]).magnitude > maskDistance // Mathf.Clamp(maskDistance * (origin - points[i]).magnitude,0.02f,0.1f)
                || (Mathf.Abs(Vector2.Dot(currentDir, lineDir.normalized)) < lineBreakDot)
                ) {

                int range = i - startIndex;
                if (range > 10 * pointBufferSize) {
                    //startIndex = startIndex + 2 * pointBufferSize;
                    //range = range - 4 * pointBufferSize;
                    List<Vector2> linePoints = points.GetRange(startIndex, range);

                    //remove Outliers
                    for (int j = 0; j < linePoints.Count -1; j++) {
                        if(Mathf.Abs(Vector2.Dot((linePoints[j + 1] - linePoints[j]).normalized, lineDir.normalized)) < 0.8f) {
                            if (DEBUG_DrawLines) {
                                DrawLine(linePoints[j + 1], linePoints[j], Color.magenta);
                            }
                            linePoints.RemoveAt(j);
                            j--;
                        }
                    }

                    Vector2 p0 = linePoints[0];
                    Vector2 p1 = linePoints[linePoints.Count- 1];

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

                    lines.Add(new Line(startPoint, endPoint, c, d,(endPoint - startPoint).magnitude));
                }
                startIndex = i +1;
                lineDir = Vector2.zero;
            } else {

            }
        }
        //Connect brokenLines
        float sqrLineConnectDist = lineConnectDist * lineConnectDist;
        for (int i = 0; i < lines.Count -1; i++) {
            var currentLine = lines[i];
            var nextLine = lines[i + 1];
            var dotP = Vector2.Dot(currentLine.direction, nextLine.direction);
            if (dotP >= lineBreakDot && Mathf.Abs(Vector2.Dot((nextLine.center - currentLine.center).normalized, currentLine.direction)) >= lineBreakDot) {// Mathf.Abs(Vector2.Dot(nextLine.center - currentLine.center, new Vector2(-currentLine.direction.y, currentLine.direction.x))) < 0.02f) {
                if ( (currentLine.p1 - nextLine.p0).sqrMagnitude < sqrLineConnectDist) {
                    lines[i] = new Line(currentLine.p0, nextLine.p1);
                    lines.RemoveAt(i + 1);
                    i--;
                }
            }
        }


        return lines;
    }




    void DrawLine3D(Vector3 a, Vector3 b, Color col) {
        Debug.DrawLine(a,
                b, col);
    }
    void DrawLine(Vector2 a, Vector2 b, Color col) {
        Debug.DrawLine(new Vector3(a.x, 0, a.y ),
                new Vector3(b.x, 0, b.y), col);
    }

    void DrawLine(Vector2 a, Vector2 b, Color col, Vector2 offset) {
        Debug.DrawLine(new Vector3(a.x + offset.x, 0, a.y + offset.y),
                new Vector3(b.x + offset.x, 0, b.y + offset.y), col);
    }
    void DrawLine(List<Vector2> points, Color col) {
        for (int j = 0; j < points.Count - 1; j++) {
            Debug.DrawLine(new Vector3(points[j].x, 0, points[j].y),
                new Vector3(points[j + 1].x, 0, points[j + 1].y), col);
        }
    }
    void DrawLine (List<Vector2> points, Color col, Vector2 offset) {
        for (int j = 0; j < points.Count - 1; j++) {
            Debug.DrawLine(new Vector3(points[j].x + offset.x, 0, points[j].y + offset.y),
                new Vector3(points[j + 1].x + offset.x, 0, points[j + 1].y + offset.y), col);
        }
    }
   

    void DrawCross(Vector3 center, Color col) {
        Debug.DrawRay(center - new Vector3(0.2f, 0, 0), new Vector3(0.4f, 0, 0), col);
        Debug.DrawRay(center - new Vector3(0, 0, 0.2f), new Vector3(0, 0, 0.4f), col);
    }




}
