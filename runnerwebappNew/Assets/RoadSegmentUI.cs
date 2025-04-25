using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.UIElements;

[Serializable]
public class RoadSegment {
    public Vector2 startPoint;
    public Vector2 startDirection;
    public Vector2 endPoint;
    public Vector2 endDirection;
    public Type type;

    public List<Lane> lanes = new List<Lane>();

    public class Lane {
    }
    public enum Type {
        OneWay,
        TwoWay,
        Bidirectional,
    }

    public Vector2 CubicHermiteSpline(float delta) {
        float t = delta;
        float t2 = t * t;
        float t3 = t2 * t;

        float h00 = 2 * t3 - 3 * t2 + 1;
        float h10 = t3 - 2 * t2 + t;
        float h01 = -2 * t3 + 3 * t2;
        float h11 = t3 - t2;

        return h00 * startPoint +
               h10 * startDirection +
               h01 * endPoint +
               h11 * endDirection;
    }

    public  Vector2 GetPointOnCircularPath( float delta) {
        // Calculate the center and radius of the circle
        Vector2 center = CalculateCircleCenter(startPoint, startDirection, endPoint);
        float radius = Vector2.Distance(center, startPoint);

        // Calculate angles
        float startAngle = (float)Math.Atan2(startPoint.y - center.y, startPoint.x - center.x);
        float endAngle = (float)Math.Atan2(endPoint.y - center.y, endPoint.x - center.x);

        // Calculate the total angle
        float totalAngle = endAngle - startAngle;
        if (totalAngle < 0) totalAngle += 2 * (float)Math.PI;

        // Calculate the angle at delta
        float angleAtDelta = startAngle + delta * totalAngle;

        // Calculate the point on the circle at angleAtDelta
        Vector2 pointOnPath = new Vector2(
            center.x + radius * (float)Math.Cos(angleAtDelta),
            center.y + radius * (float)Math.Sin(angleAtDelta)
        );

        return pointOnPath;
    }

    private static Vector2 CalculateCircleCenter(Vector2 startPos, Vector2 startDir, Vector2 endPos) {
        // Calculate the perpendicular bisector of startPos and endPos
        Vector2 midPoint = (startPos + endPos) / 2;
        Vector2 perpendicularDir = new Vector2(startDir.y, -startDir.x);

        // Calculate intersection of perpendicular bisector and the line
        Vector2 p1 = startPos;
        Vector2 p2 = startPos + perpendicularDir;

        Vector2 p3 = endPos;
        Vector2 p4 = midPoint + perpendicularDir;

        // Line p1-p2 represented as a1x + b1y = c1
        float a1 = p2.y - p1.y;
        float b1 = p1.x - p2.x;
        float c1 = a1 * (p1.x) + b1 * (p1.y);

        // Line p3-p4 represented as a2x + b2y = c2
        float a2 = p4.y - p3.y;
        float b2 = p3.x - p4.x;
        float c2 = a2 * (p3.x) + b2 * (p3.y);

        float determinant = a1 * b2 - a2 * b1;

        if (determinant == 0) {
            throw new InvalidOperationException("Lines are parallel, cannot form a circle.");
        } else {
            float x = (b2 * c1 - b1 * c2) / determinant;
            float y = (a1 * c2 - a2 * c1) / determinant;
            return new Vector2(x, y);
        }
    }


    public static float asdf = 1.2f;
    public static void CircularArcSpline(float delta, Vector2 startPoint, Vector2 startDirection, Vector2 endPoint, Vector2 endDirection, out Vector2 position, out Vector2 direction) {

        float dist = Vector2.Distance(startPoint, endPoint);

        // Normalize and scale directions
        var startDirection2 = startDirection * dist * asdf;
        var endDirection2 = endDirection * dist * asdf;

        // Hermite basis functions
        float t = delta;
        float t2 = t * t;
        float t3 = t2 * t;

        float h00 = 2 * t3 - 3 * t2 + 1;
        float h10 = t3 - 2 * t2 + t;
        float h01 = -2 * t3 + 3 * t2;
        float h11 = t3 - t2;

        // Calculate position
        position = h00 * startPoint +
                           h10 * startDirection2 +
                           h01 * endPoint +
                           h11 * endDirection2;

        // Calculate direction (derivative of the Hermite spline)
        float h00_der = 6 * t2 - 6 * t;
        float h10_der = 3 * t2 - 4 * t + 1;
        float h01_der = -6 * t2 + 6 * t;
        float h11_der = 3 * t2 - 2 * t;

        direction = h00_der * startPoint +
                            h10_der * startDirection2 +
                            h01_der * endPoint +
                            h11_der * endDirection2;

        direction = direction.normalized;
    }

public void CircularArcSpline(float delta, out Vector2 position, out Vector2 direction) {
        CircularArcSpline(delta,startPoint, startDirection, endPoint, endDirection,  out position, out direction);  
    }

    public  Vector2 MinimumTurnSpline(float delta) {
    float minTurnRadius = 1; // Adjust this value to set the minimum turn radius
    float maxControlPointDistance = 200f; // Maximum distance for control points

    // Normalize directions
    startDirection = startDirection.normalized;
    endDirection = endDirection.normalized;

    // Calculate the direct vector between points
    Vector2 directVector = endPoint - startPoint;
    float directDistance = directVector.magnitude;

    // Calculate control points
    Vector2 control1 = startPoint + startDirection * Math.Max(directDistance / 2, minTurnRadius);
    Vector2 control2 = endPoint - endDirection * Math.Max(directDistance / 2, minTurnRadius);

    // Adjust control points if they're too far from start/end points
    if (Vector2.Distance(control1, startPoint) > maxControlPointDistance) {
        control1 = startPoint + startDirection * maxControlPointDistance;
    }
    if (Vector2.Distance(control2, endPoint) > maxControlPointDistance) {
        control2 = endPoint - endDirection * maxControlPointDistance;
    }

    // Ensure minimum curvature
    Vector2 midPoint = (startPoint + endPoint) / 2;
    Vector2 perpendicular = new Vector2(-directVector.y, directVector.x);
    perpendicular = perpendicular.normalized * minTurnRadius;

    control1 += perpendicular;
    control2 += perpendicular;

    // Cubic Bézier formula
    float t = delta;
    float u = 1 - t;
    float tt = t * t;
    float uu = u * u;
    float uuu = uu * u;
    float ttt = tt * t;

    Vector2 result = uuu * startPoint +
                     3 * uu * t * control1 +
                     3 * u * tt * control2 +
                     ttt * endPoint;

    return result;
}

}

[RequireComponent(typeof(CanvasRenderer))]
public class RoadSegmentUI : MaskableGraphic //could extend Graphic if you don't need it maskable
{
    public RoadSegment segment;
    [SerializeField]
    private RoadNodeUI _startNode;
    [SerializeField]
    private RoadNodeUI _endNode;
    public RoadNodeUI startNode { get { return _startNode; } set { _startNode?.connectedSegments.Remove(this); _startNode = value; _startNode.connectedSegments.Add(this); } }
    public RoadNodeUI endNode { get { return _endNode; } set { _endNode?.connectedSegments.Remove(this); _endNode = value; _endNode.connectedSegments.Add(this); } }

    public List<LaneUI> lanesProDir = new List<LaneUI>();
    public List<LaneUI> lanesConDir = new List<LaneUI>();

    public List<Vector2> roadSplinePositions = new List<Vector2>();  
    public List<Vector2> roadSplineDirections = new List<Vector2>();  
    public List<Vector2> roadSplineTangents = new List<Vector2>();  

    public float widthRight { get { return lanesProDir.Sum(val => val.width); } }
    public float widthLeft { get { return lanesConDir.Sum(val => val.width); } }

    public void Update() {
        this.SetVerticesDirty();
        float length = (segment.startPoint - segment.endPoint).magnitude;
        int segments = Mathf.CeilToInt(length / 0.1f) + 1;
        Vector2 lastPos = segment.startPoint;
        roadSplinePositions.Clear();
        roadSplineDirections.Clear();
        roadSplineTangents.Clear();
        float uvx = 0;
        for (int i = 0; i <= segments; i++) {
            segment.CircularArcSpline((i / (float)segments), out Vector2 pi, out Vector2 di);
            float l = (lastPos - pi).magnitude;
            
            uvx += l * 5;
            Vector2 cn = di;
            Vector2 ct = new Vector2(cn.y, -cn.x);

            roadSplinePositions.Add(pi);
            roadSplineDirections.Add(di);
            roadSplineTangents.Add(new Vector2(di.y,-di.x));
            lastPos = pi;

        }

        float currentOffset = 0;
        for (int i = 0; i < lanesProDir.Count; i++) {
            var lane = lanesProDir[i];
            lane.fullSplinePoints.Clear();
            lane.fullSplineDirections.Clear();
            lane.fullSplineTangents.Clear();
            for (int j = 0;roadSplinePositions.Count > j; j++) {
                lane.fullSplineTangents.Add(roadSplineTangents[j]);
                lane.fullSplineDirections.Add(roadSplineDirections[j]);
                lane.fullSplinePoints.Add(roadSplinePositions[j] + roadSplineTangents[j] * (currentOffset + lane.width * 0.5f));
            }
            currentOffset += lane.width;
        }

        currentOffset = 0;
        for (int i = 0; i < lanesConDir.Count; i++) {
            var lane = lanesConDir[i];
            lane.fullSplinePoints.Clear();
            lane.fullSplineDirections.Clear();
            lane.fullSplineTangents.Clear();
            for (int j = roadSplinePositions.Count-1; j >= 0; j--) {
                lane.fullSplineTangents.Add(-roadSplineTangents[j]);
                lane.fullSplineDirections.Add(-roadSplineDirections[j]);
                lane.fullSplinePoints.Add(roadSplinePositions[j] - roadSplineTangents[j] * (currentOffset + lane.width * 0.5f));
            }
            currentOffset += lane.width;
        }
    }

    //if you set the texture from code, make sure to call this.SetMaterialDirty();
    //if you want to force the vertices to be redrawn, call this.SetVerticesDirty();

   

    protected override void OnPopulateMesh(VertexHelper vh) {

        vh.Clear();

        //segment.startDirection = segment.startDirection.normalized;
        //segment.endDirection = segment.endDirection.normalized;
        //
        //segment.endPoint = test.localPosition;
        //
        //if(Vector2.Dot(segment.startDirection, segment.endPoint - segment.startPoint)< 0) {
        //    Vector2 startTangent = new Vector2(segment.startDirection.y, -segment.startDirection.x);
        //    segment.endPoint = startTangent * Vector2.Dot(startTangent, segment.endPoint - segment.startPoint) + segment.startPoint;
        //} 
        //
        //
        //segment.endDirection = (Quaternion.Euler(0, 0, Mathf.Clamp(Vector2.SignedAngle(segment.startDirection, segment.endPoint) * 2, -180,180)) * (Vector3)segment.startDirection).normalized;

        float length = (segment.startPoint - segment.endPoint).magnitude;



        //vh.AddVert(position0 - (Vector2)p0.transform.right * 0.1f, color32, new Vector2(0, 0));
        //vh.AddVert(position0 + (Vector2)p0.transform.right * 0.1f, color32, new Vector2(0, 1));

        int segments = Mathf.CeilToInt(length / 0.1f) + 1;
        Vector2 lastPos = segment.startPoint;
        float uvx = 0;
        for (int i = 0; i <= segments; i++) {
            segment.CircularArcSpline((i / (float)segments), out Vector2 pi, out Vector2 di);
            float l = (lastPos - pi).magnitude;

            uvx += l;
            Vector2 cn = di;
            Vector2 ct = new Vector2(cn.y, -cn.x);

            vh.AddVert(pi + ct * 0.02f, Color.green, new Vector2(uvx, 0));
            vh.AddVert(pi - ct * 0.02f, Color.green, new Vector2(uvx, 1));

            lastPos = pi;
        }




        for (int i = 0; i < segments; i++) {
            vh.AddTriangle(i * 2 + 0, i * 2 + 1, i * 2 + 2);
            vh.AddTriangle(i * 2 + 2, i * 2 + 1, i * 2 + 3);
        }
    }

}