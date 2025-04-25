using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public class RoadEditPreviewTool : MaskableGraphic
{
    public Vector2 startPoint;
    public Vector2 startDirection;
    public Vector2 endPoint;
    public Vector2 endDirection;

    public RectTransform positionIndicator;
    public RectTransform directionIndicator;

    public CreationProgress progress;
    public enum CreationProgress {
        none,
        startPoint,
        startDir,
        endPoint
    }

    public void Update() {
        this.SetVerticesDirty();

        switch (progress) {
            case CreationProgress.startPoint:
                positionIndicator.gameObject.SetActive(true);
                positionIndicator.localPosition = startPoint;
                directionIndicator.gameObject.SetActive(false);
                break;
            case CreationProgress.startDir:
                positionIndicator.gameObject.SetActive(true);
                directionIndicator.gameObject.SetActive(true);
                directionIndicator.localRotation = Quaternion.Euler(0, 0, Vector2.SignedAngle(Vector2.up, startDirection));
                break;
            case CreationProgress.endPoint:
                positionIndicator.gameObject.SetActive(true);
                directionIndicator.gameObject.SetActive(true);
                positionIndicator.localPosition = endPoint;
                directionIndicator.localRotation = Quaternion.Euler(0, 0, Vector2.SignedAngle(Vector2.up, endDirection));
                break;
            default:
                positionIndicator.gameObject.SetActive(false);
                directionIndicator.gameObject.SetActive(false);
                break;
        }

    }

    protected override void OnPopulateMesh(VertexHelper vh) {

        vh.Clear();
        if(progress != CreationProgress.endPoint) {
            return;
        }
        float length = (startPoint - endPoint).magnitude;

        int segments = Mathf.CeilToInt(length / 0.1f) + 1;
        Vector2 lastPos = startPoint;
        float uvx = 0;
        for (int i = 0; i <= segments; i++) {
            RoadSegment.CircularArcSpline((i / (float)segments), startPoint, startDirection, endPoint, endDirection, out Vector2 pi, out Vector2 di);
            float l = (lastPos - pi).magnitude;

            uvx += l * 5;
            Vector2 cn = di;
            Vector2 ct = new Vector2(cn.y, -cn.x);

            vh.AddVert(pi + ct * 0.1f , Color.gray, new Vector2(uvx, 0));
            vh.AddVert(pi - ct * 0.1f , Color.gray, new Vector2(uvx, 1));

            lastPos = pi;
        }


        for (int i = 0; i < segments; i++) {
            vh.AddTriangle(i * 2 + 0, i * 2 + 1, i * 2 + 2);
            vh.AddTriangle(i * 2 + 2, i * 2 + 1, i * 2 + 3);
        }
    }


    public bool clicked;
    public IEnumerator CreateRoadSegment() {
        clicked = false;
        gameObject.SetActive(true);
        progress = RoadEditPreviewTool.CreationProgress.startPoint;

        RoadNodeUI startNodeHit = null;
        RoadSegmentUI startRoadHit = null;
        float startRoadHitDelta = 0;
        while (!clicked) {
            startPoint = FindObjectOfType<MapView>().origin.worldToLocalMatrix.MultiplyPoint(Input.mousePosition);
            //startPoint = SnapToRoad(startPoint);
            startPoint = RoadEditor.main.Snap(startPoint, out startNodeHit, out startRoadHit, out startRoadHitDelta);
            yield return new WaitForEndOfFrame();
        }
        clicked = false;

        progress = RoadEditPreviewTool.CreationProgress.startDir;
        while (!clicked) {
            startDirection = ((Vector2)FindObjectOfType<MapView>().origin.worldToLocalMatrix.MultiplyPoint(Input.mousePosition) - startPoint).normalized;
            yield return new WaitForEndOfFrame();
        }
        clicked = false;

        progress = RoadEditPreviewTool.CreationProgress.endPoint;

        RoadNodeUI endNodeHit = null;
        RoadSegmentUI endRoadHit = null;
        float endRoadHitDelta = 0;
        while (true) {

            while (!clicked) {
                endPoint = FindObjectOfType<MapView>().origin.worldToLocalMatrix.MultiplyPoint(Input.mousePosition);

                if (Vector2.Dot(startDirection, endPoint - startPoint) < 0) {
                    Vector2 startTangent = new Vector2(startDirection.y, -startDirection.x);
                    endPoint = startTangent * Vector2.Dot(startTangent, endPoint - startPoint) + startPoint;
                }
                if ((endPoint - startPoint).magnitude < 0.3f) {
                    endPoint = startPoint + (endPoint - startPoint).normalized * 0.3f;
                }
                endPoint = RoadEditor.main.Snap(endPoint, out endNodeHit, out endRoadHit, out endRoadHitDelta);


                endDirection = (Quaternion.Euler(0, 0, Mathf.Clamp(Vector2.SignedAngle(startDirection, endPoint - startPoint) * 2, -180, 180)) * (Vector3)startDirection).normalized;
                yield return new WaitForEndOfFrame();
            }
            clicked = false;

            if (startNodeHit == null) {
                if (startRoadHit != null) {
                    startNodeHit = RoadEditor.main.CreateRoadNode(startPoint);//TODO split roads
                    RoadEditor.main.SplitRoad(startNodeHit, startRoadHit, startRoadHitDelta);
                } else {
                    startNodeHit = RoadEditor.main.CreateRoadNode(startPoint);
                }
            }
            bool endConnected = false;
            if (endNodeHit == null) {
                if (endRoadHit != null) {
                    endNodeHit = RoadEditor.main.CreateRoadNode(endPoint);//TODO split roads
                    RoadEditor.main.SplitRoad(endNodeHit, endRoadHit, endRoadHitDelta);
                    endConnected = true;
                } else {
                    endNodeHit = RoadEditor.main.CreateRoadNode(endPoint);
                }
            } else {
                endConnected = true;
            }
            RoadEditor.main.CreateRoadSegment(startNodeHit, startDirection, endNodeHit, endDirection);

            startPoint = endPoint;
            startDirection = endDirection;
            startNodeHit = endNodeHit;
            endNodeHit = null;

            if (endConnected) {
                RoadEditor.main.EndRoadCreation();
                break;
            }
        }
    }
}
