using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using static RoadEditor;

public class RoadEditor : MonoBehaviour
{
    public static RoadEditor main;
    public List<RoadSegmentUI> segments;
    public List<RoadNodeUI> nodes;

    public RectTransform roadSegmentContainer;


    public RoadEditPreviewTool roadCreationTool;

    public RoadSegmentUI roadsegmentUIPrefab;
    public RoadNodeUI roadNodeUIPrefab;
    public LaneUI roadLaneUIPrefab;


    private void OnEnable() {
        main = this;
    }
    public void Update() {
      

      
    }
    Coroutine createRoadCoroutine;
    public void StartCreateRoadSegment() {
        if (createRoadCoroutine == null) {
            roadCreationTool.gameObject.SetActive(true);
            createRoadCoroutine = StartCoroutine(roadCreationTool.CreateRoadSegment());
        } else {
            EndRoadCreation();
        }
    }

    public void EndRoadCreation() {
        if(createRoadCoroutine != null) {
            roadCreationTool.gameObject.SetActive(false);
            StopCoroutine(createRoadCoroutine);
            createRoadCoroutine = null;
        }
    }

    public Vector2 Snap(Vector2 position, out RoadNodeUI nodeHit, out RoadSegmentUI roadHit, out float roadHitDelta) {
        roadHit= null;
        float minDist = float.MaxValue;
        nodeHit = null;
        roadHitDelta = 0;
        for (int i = 0; i < nodes.Count; i++) {
            var node = nodes[i];
            float d = (position - (Vector2)node.transform.localPosition).magnitude;
            if (d < minDist) {
                minDist = d;
                nodeHit = node;
            }
        }
        if(minDist <= 0.3f) {
            return (Vector2)nodeHit.transform.localPosition;
        } else {
            nodeHit = null;
        }
        Vector2 roadHitPos = position;
        minDist = float.MaxValue;
        for (int i = 0; i < segments.Count; i++) {
            var segment = segments[i].segment;
            var midPoint = (segment.startPoint + segment.endPoint) / 2;
            var length = (segment.startPoint + segment.endPoint).magnitude;

            //if ((segment.startPoint - position).magnitude < 0.3f) {
            //    roadHitPos = segment.startPoint;
            //    minDist = (segment.startPoint - position).magnitude;
            //    continue;
            //}
            //if ((segment.endPoint - position).magnitude < 0.3f) {
            //    roadHitPos = segment.endPoint;
            //    minDist = (segment.endPoint - position).magnitude;
            //    continue;
            //}

            if ((position - midPoint).magnitude < length / 2 + 0.5f) {
                int subdivisions = Mathf.CeilToInt(length / 0.1f) + 1;
                Vector2 lastPos = segment.startPoint;
                float uvx = 0;
                for (int j = 1; j <= subdivisions; j++) {
                    var delta = (j / (float)subdivisions);
                    segment.CircularArcSpline(delta, out Vector2 pi, out Vector2 di);
                    Vector2 cp = ClosestPointOnLine(lastPos, pi, position);
                    float cd = (cp - position).magnitude;
                    if (cd < minDist) {
                        minDist = cd;
                        roadHitPos = cp;
                        roadHitDelta = delta;
                        roadHit = segments[i];
                    }
                    lastPos = pi;
                }
            }
        }
        if(minDist < 0.3f) {
            return roadHitPos;
        } else {
            roadHit = null;
        }
        return minDist < 0.3f ? roadHitPos : position;
    }

    public static Vector2 ClosestPointOnLine(Vector2 p0, Vector2 p1, Vector2 p) {
        var rel = p - p0;
        var comp = p1 - p0;
        float mag = comp.magnitude;
        return Mathf.Clamp01(Vector2.Dot(rel, comp) / mag / mag) * comp + p0;
    }
   

    public RoadNodeUI CreateRoadNode(Vector2 position) {
       var result =  Instantiate(roadNodeUIPrefab, roadSegmentContainer);
        result.transform.localPosition = position;
        nodes.Add(result);
        return result;
    }
    public RoadSegmentUI CreateRoadSegment(RoadNodeUI start, Vector2 startDir, RoadNodeUI end, Vector2 endDir) {
        var result = Instantiate(roadsegmentUIPrefab, roadSegmentContainer);
        result.segment.startPoint = start.transform.localPosition;
        result.segment.startDirection = startDir;
        result.segment.endPoint = end.transform.localPosition;
        result.segment.endDirection = endDir;
        result.startNode = start;
        result.endNode = end;

        CreateRoadLane(result, false);
        CreateRoadLane(result, true);
        segments.Add(result);
        return result;
    }
    public LaneUI CreateRoadLane(RoadSegmentUI road, bool proDir) {
        var result = Instantiate(roadLaneUIPrefab, road.transform);
        result.parent = road;
        if (proDir) {
            road.lanesProDir.Add(result);
        } else {
            road.lanesConDir.Add(result);
        }
        return result;
    }

    public void SplitRoad(RoadNodeUI centerNode, RoadSegmentUI road, float delta) {
        RoadNodeUI end = road.endNode;
        road.segment.CircularArcSpline(delta, out _, out Vector2 deltaDir);

        CreateRoadSegment(centerNode, deltaDir, end, road.segment.endDirection);
        road.endNode = centerNode;
        road.segment.endDirection = deltaDir;
        road.segment.endPoint = centerNode.transform.localPosition;

    }

    public void OnMapClick() {
        roadCreationTool.clicked = true;
    }

}
