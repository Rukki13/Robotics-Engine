using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using static RoadSegment;

public class RoadNode {

}

[RequireComponent(typeof(CanvasRenderer))]
public class RoadNodeUI : MaskableGraphic
{

    public List<RoadSegmentUI> connectedSegments;
    public List<LaneUI> lanesIn = new List<LaneUI>();
    public List<LaneUI> lanesOut = new List<LaneUI>();


    public void Update() {
        this.SetVerticesDirty();
        lanesOut.Clear();
        lanesIn.Clear();
        for (int i = 0; i < connectedSegments.Count; i++) {
            var road = connectedSegments[i];
            bool isStart = road.startNode == this;

            float offset = 0;
            for (int j = 0; j < road.lanesProDir.Count; j++) {
                var lane = road.lanesProDir[j];
                if (isStart) {
                    //lane.startDirection = road.segment.startDirection;
                    //var tangent = new Vector2(lane.startDirection.y, -lane.startDirection.x);
                    //lane.startPoint = road.segment.startPoint + tangent * (offset + lane.width * 0.5f);
                    lanesOut.Add(lane);
                } else {
                    //lane.endDirection = road.segment.endDirection;
                    //var tangent = new Vector2(lane.endDirection.y, -lane.endDirection.x);
                    //lane.endPoint = road.segment.endPoint + tangent * (offset + lane.width * 0.5f);
                    lanesIn.Add(lane);
                }
                offset += lane.width;
            }
            offset = 0;
            for (int j = 0; j < road.lanesConDir.Count; j++) {
                var lane = road.lanesConDir[j];
                if (isStart) {
                    //lane.startDirection = -road.segment.endDirection;
                    //var tangent = new Vector2(lane.startDirection.y, -lane.startDirection.x);
                    //lane.startPoint = road.segment.endPoint + tangent * (offset + lane.width * 0.5f);
                    lanesIn.Add(lane);
                } else {
                    //lane.endDirection = -road.segment.startDirection;
                    //var tangent = new Vector2(lane.endDirection.y, -lane.endDirection.x);
                    //lane.endPoint = road.segment.startPoint + tangent * (offset + lane.width * 0.5f);
                    lanesOut.Add(lane);
                }
                offset += lane.width;
            }
        }

        CalculateFootprint();
        //for (int i = 0; i < lanesOut.Count; i++) {
        //    var lane = lanesOut[i];
        //    lane.startIndex = 0;
        //    lane.startDelta = 0;
        //    bool hit = false;
        //    for (int j = 0; j < lane.fullSplinePoints.Count - 1 && !hit; j++) {
        //
        //        for (int k = convexHull.Count - 1, k1 = 0; k1 < convexHull.Count && !hit; k = k1++) {
        //            if (LineSegmentsIntersectDelta(lane.fullSplinePoints[j] + lane.fullSplineTangents[j] * lane.width * 0.5f, lane.fullSplinePoints[j + 1] + lane.fullSplineTangents[j+1] * lane.width * 0.5f, convexHull[k], convexHull[k1], out float delta)) {
        //                hit = true;
        //                lane.startIndex = j;
        //                lane.startDelta = delta;
        //            }else if(LineSegmentsIntersectDelta(lane.fullSplinePoints[j] - lane.fullSplineTangents[j] * lane.width * 0.5f, lane.fullSplinePoints[j + 1] - lane.fullSplineTangents[j + 1] * lane.width * 0.5f, convexHull[k], convexHull[k1], out float delta2)) {
        //                hit = true;
        //                lane.startIndex = j;
        //                lane.startDelta = delta2;
        //            }
        //        }
        //    }
        //}
        for (int i = 0; i < lanesOut.Count; i++) {
            var lane = lanesOut[i];
            lane.startIndex = 0;
            bool hit = false;

            for (int j = 0; j < lane.fullSplinePoints.Count; j++) {
                if(!ContainsPoint(convexHull, lane.fullSplinePoints[j] + lane.fullSplineTangents[j] * lane.width * 0.5f ) &&
                    !ContainsPoint(convexHull, lane.fullSplinePoints[j] - lane.fullSplineTangents[j] * lane.width * 0.5f)) {
                    lane.startIndex = j;
                    lane.startPoint = lane.fullSplinePoints[j];
                    lane.startDirection = lane.fullSplineDirections[j];
                    break;
                }
            }
        }
        for (int i = 0; i < lanesIn.Count; i++) {
            var lane = lanesIn[i];
            lane.endIndex = lane.fullSplinePoints.Count-1;

            for (int j = lane.fullSplinePoints.Count -1; j >= 0; j--) {
                if (!ContainsPoint(convexHull, lane.fullSplinePoints[j] + lane.fullSplineTangents[j] * lane.width * 0.5f) &&
                    !ContainsPoint(convexHull, lane.fullSplinePoints[j] - lane.fullSplineTangents[j] * lane.width * 0.5f)) {
                    lane.endIndex = j;
                    lane.endPoint = lane.fullSplinePoints[j];
                    lane.endDirection = lane.fullSplineDirections[j];
                    break;
                }
            }
            //bool hit = false;
            //for (int j = 0;j < lane.fullSplinePoints.Count -1 && !hit; j++) {
            //    for (int k = convexHull.Count-1, k1 = 0; k1 < convexHull.Count && !hit; k =k1++) {
            //        if (LineSegmentsIntersectDelta(lane.fullSplinePoints[j], lane.fullSplinePoints[j + 1], convexHull[k], convexHull[k1], out float delta)) {
            //            hit = true;
            //            lane.endIndex = j;
            //            lane.endDelta = delta;
            //        }
            //    }
            //}
        }
       
    }


    public bool ContainsPoint(List<Vector2> points, Vector2 point) {
        if (points == null || points.Count < 3)
            return false;

        bool isInside = false;
        int vertexCount = points.Count;

        for (int i = 0, j = vertexCount - 1; i < vertexCount; j = i++) {
            if (((points[i].y > point.y) != (points[j].y > point.y)) &&
                (point.x < (points[j].x - points[i].x) * (point.y - points[i].y) / (points[j].y - points[i].y) + points[i].x)) {
                isInside = !isInside;
            }
        }

        return isInside;
    }


    protected override void OnPopulateMesh(VertexHelper vh) {
            vh.Clear();
        Vector2 lp = transform.localPosition;
        if (convexHull.Count > 2) {
            var p = new Polygon(convexHull);
            EarClipping clipping = new EarClipping();
            clipping.SetupClipping(p);
            var indices = clipping.Triangulate();

            var color32 = (Color32)color;

            for (int i = 0; i < convexHull.Count; i++) {
                vh.AddVert(convexHull[i]- lp, color32, convexHull[i]);
            }
            for (int i = 0; i < indices.Length; i += 3) {
                vh.AddTriangle(indices[0 + i], indices[1 + i], indices[2 + i]);

            }
        }
        
        for (int i = 0; i < lanesIn.Count; i++) {
            var laneIn = lanesIn[i];
            for (int j = 0; j < lanesOut.Count; j++) {
                var laneOut = lanesOut[j];
                if(connectedSegments.Count > 1 && laneIn.parent == laneOut.parent) {
                    continue;
                }
                Vector2 p0 = laneIn.endPoint;
                Vector2 d0 = laneIn.endDirection;
                Vector2 p1 = laneOut.startPoint;
                Vector2 d1 = laneOut.startDirection;
                float w0 = laneIn.width;
                float w1 = laneOut.width;
                float length = (p0 - p1).magnitude;
                int segments = Mathf.CeilToInt(length / 0.1f) + 1;
                int vc = vh.currentVertCount;
                for (int k = 0; k <= segments; k++) {
                    float delta = (k / (float)segments);
                    RoadSegment.CircularArcSpline(delta, p0, d0,p1,d1, out Vector2 pi, out Vector2 di);
                    float wc = Mathf.Lerp(w0, w1, delta);
                    Vector2 cn = di;
                    Vector2 ct = new Vector2(cn.y, -cn.x);
                    vh.AddVert(pi - lp + ct * wc * 0.25f, Color.blue, new Vector2(0,0));
                    vh.AddVert(pi - lp - ct * wc * 0.25f, Color.blue, new Vector2(0,0));
        
                }


                for (int k = 0; k < segments; k++) {
                    vh.AddTriangle(vc + k * 2 + 0,vc + k * 2 + 1, vc + k * 2 + 2);
                    vh.AddTriangle(vc + k * 2 + 2,vc + k * 2 + 1, vc + k * 2 + 3);
                }
            }

        }
        //if(connectedSegments.Count == 1) {
        //    var currentSegment = connectedSegments[0];
        //    vh.AddVert(Vector2.zero, Color.gray, new Vector2(0, 0));
        //    bool isStart = currentSegment.startNode == this;
        //
        //
        //
        //
        //    switch (currentSegment.segment.type) {
        //        case RoadSegment.Type.OneWay:
        //            break;
        //        case RoadSegment.Type.TwoWay:
        //            Vector2 sd = isStart ? -currentSegment.segment.startDirection : currentSegment.segment.endDirection;
        //            for (int i = -10; i <= 10; i++) {
        //                vh.AddVert(Quaternion.Euler(0,0, (i / 10.0f )* 90) * sd, Color.gray, new Vector2(0, 0));
        //            }
        //            for (int i = 0; i < 21; i++) {
        //                vh.AddTriangle(0, i, i + 1);
        //            }
        //            break;
        //        case RoadSegment.Type.Bidirectional:
        //            break;
        //        default:
        //            break;
        //    }
        //} else if (connectedSegments.Count == 2) {
        //
        //}else {
        //
        //}

    }

    void CalculateFootprint() {
        List<Vector2> corners = new List<Vector2>();
        connectedSegments = connectedSegments.OrderBy(val => Vector2.SignedAngle(val.startNode == this ? val.segment.startDirection : -val.segment.endDirection, Vector2.up)).ToList();
        if (debugIndex > -1) {
            Debug.Log("asdf");
        }
        List<List<Vector2>> outerLines = new List<List<Vector2>>();
        for (int i = 0; i < connectedSegments.Count; i++) {
            var road = connectedSegments[i];
            bool isStart = road.startNode == this;

            Vector2 tangent;
            Vector2 pos;
            if (isStart) {
                pos = road.segment.startPoint;
                tangent = new Vector2(road.segment.startDirection.y, -road.segment.startDirection.x);

                List<Vector2> or = new List<Vector2>();
                List<Vector2> ol = new List<Vector2>();

                or.Add(road.roadSplinePositions[0] + road.roadSplineTangents[0] * road.widthRight - road.roadSplineDirections[0] * 3);
                ol.Add(road.roadSplinePositions[0] - road.roadSplineTangents[0] * road.widthLeft  - road.roadSplineDirections[0] * 3);
                for (int j = 0; j < road.roadSplinePositions.Count; j++) {
                    or.Add(road.roadSplinePositions[j] + road.roadSplineTangents[j] * road.widthRight);
                    ol.Add(road.roadSplinePositions[j] + -road.roadSplineTangents[j] * road.widthLeft);
                }
                outerLines.Add(ol);
                outerLines.Add(or);
            } else {
                pos = road.segment.endPoint;
                tangent = new Vector2(road.segment.endDirection.y, -road.segment.endDirection.x);

                var pr = road.roadSplinePositions.ToArray().Reverse().ToList();
                var tr = road.roadSplineTangents.Select(val => -val).Reverse().ToList();
                var dr = road.roadSplineDirections.Select(val => -val).Reverse().ToList();
                List<Vector2> or = new List<Vector2>();
                List<Vector2> ol = new List<Vector2>();
                or.Add(pr[0] - tr[0] * road.widthRight - dr[0] * 3);
                ol.Add(pr[0] + tr[0] * road.widthLeft - dr[0] * 3);
                for (int j = 0; j < road.roadSplinePositions.Count; j++) {
                    or.Add(pr[j] + -tr[j] * road.widthRight);
                    ol.Add(pr[j] + tr[j] * road.widthLeft);
                }
                outerLines.Add(or);
                outerLines.Add(ol);
            }
            corners.Add(pos + road.widthRight * tangent);
            corners.Add(pos + road.widthLeft * -tangent);
        }

       
        if(debugIndex > -1) {
            var deb = outerLines[debugIndex];
            for (int i = 0; i < deb.Count - 1; i++) {
                Debug.DrawLine(deb[i], deb[i + 1]);
            }
        }
        for (int i = 0, j = outerLines.Count - 1; i < outerLines.Count; j = i + 1, i += 2) {
            if (FindIntersection(outerLines[i], outerLines[j], out var intersection)) {
                corners.Add(intersection);
            }
        }
        convexHull = GetConvexHull(corners);
        Vector2 lp = transform.localPosition;

        convexHull = convexHull.Select(val => val + (val - lp).normalized * 0.1f).ToList();
    }

    public int debugIndex = -1;
    public List<Vector2> convexHull = new List<Vector2>();

    public static List<Vector2> GetConvexHull(List<Vector2> points) {
        if (points.Count <= 3)
            return new List<Vector2>(points);

        // Find the point with the lowest y-coordinate (and leftmost if tie)
        Vector2 pivot = points[0];
        for (int i = 1; i < points.Count; i++) {
            if (points[i].y < pivot.y || (points[i].y == pivot.y && points[i].x < pivot.x))
                pivot = points[i];
        }

        // Sort points by polar angle with respect to pivot
        points.Sort((a, b) => CompareAngles(pivot, a, b));

        // Build the convex hull
        Stack<Vector2> hull = new Stack<Vector2>();
        hull.Push(points[0]);
        hull.Push(points[1]);

        for (int i = 2; i < points.Count; i++) {
            Vector2 top = hull.Pop();
            while (hull.Count > 0 && CrossProduct(hull.Peek(), top, points[i]) <= 0)
                top = hull.Pop();
            hull.Push(top);
            hull.Push(points[i]);
        }

        return new List<Vector2>(hull);
    }

    private static int CompareAngles(Vector2 pivot, Vector2 a, Vector2 b) {
        float angleA = (float)Math.Atan2(a.y - pivot.y, a.x - pivot.x);
        float angleB = (float)Math.Atan2(b.y - pivot.y, b.x - pivot.x);
        return angleA.CompareTo(angleB);
    }

    private static float CrossProduct(Vector2 o, Vector2 a, Vector2 b) {
        return (a.x - o.x) * (b.y - o.y) - (a.y - o.y) * (b.x - o.x);
    }

    public static bool FindIntersection(List<Vector2> lineA, List<Vector2> lineB, out Vector2 intersection) {
        intersection = Vector2.zero;

        
        for (int i = 0; i < lineA.Count - 1; i++) {
            for (int j = 0; j < lineB.Count - 1; j++) {
                if (LineSegmentsIntersect(lineA[i], lineA[i + 1], lineB[j], lineB[j + 1], out Vector2 intersectionPoint)) {
                    intersection = intersectionPoint;
                    return true;
                }
            }
        }

        return false;
    }

    private static bool LineSegmentsIntersect(Vector2 p1, Vector2 p2, Vector2 p3, Vector2 p4, out Vector2 intersection) {
        float dx1 = p2.x - p1.x;
        float dy1 = p2.y - p1.y;
        float dx2 = p4.x - p3.x;
        float dy2 = p4.y - p3.y;

        float denominator = (dy2 * dx1 - dx2 * dy1);

        float t = (dx2 * (p1.y - p3.y) - dy2 * (p1.x - p3.x)) / denominator;
        float u = (dx1 * (p1.y - p3.y) - dy1 * (p1.x - p3.x)) / denominator;

        if (t >= 0 && t <= 1 && u >= 0 && u <= 1) {
            intersection = new Vector2(p1.x + t * dx1, p1.y + t * dy1);
            return true;
        }

        intersection = Vector2.zero;
        return false;
    }
    private static bool LineSegmentsIntersectDelta(Vector2 p1, Vector2 p2, Vector2 p3, Vector2 p4, out float delta) {
        float dx1 = p2.x - p1.x;
        float dy1 = p2.y - p1.y;
        float dx2 = p4.x - p3.x;
        float dy2 = p4.y - p3.y;

        float denominator = (dy2 * dx1 - dx2 * dy1);

        float t = (dx2 * (p1.y - p3.y) - dy2 * (p1.x - p3.x)) / denominator;
        float u = (dx1 * (p1.y - p3.y) - dy1 * (p1.x - p3.x)) / denominator;

        if (t >= 0 && t <= 1 && u >= 0 && u <= 1) {
            delta = t;
            return true;
        }

        delta = 0;
        return false;
    }


}
