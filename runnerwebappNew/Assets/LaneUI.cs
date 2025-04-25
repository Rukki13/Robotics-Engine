using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public class LaneUI : MaskableGraphic {
    public RoadSegmentUI parent;
    public Type type;

    public Vector2 startPoint;
    public Vector2 endPoint;
    public Vector2 startDirection;
    public Vector2 endDirection;
    public float width = 0.4f;
    public Texture2D tex;
    public override Texture mainTexture => tex;

    public List<Vector2> fullSplinePoints = new List<Vector2>();
    public List<Vector2> fullSplineDirections = new List<Vector2>();
    public List<Vector2> fullSplineTangents = new List<Vector2>();

    public int startIndex;
    public int endIndex;
    public float startDelta;
    public float endDelta;




    public enum Type {
        OneWay,
        Bidirectional,
    }

    public void Update() {
        this.SetVerticesDirty();
    }
    public AllowedDirections allowedDirections;
    [System.Flags]
    public enum AllowedDirections {
        RightTurn,
        LeftTurn,
        Straight
    }
    protected override void OnPopulateMesh(VertexHelper vh) {

        vh.Clear();

        Vector2 lastPos = fullSplinePoints[startIndex+1];

        //vh.AddVert(Vector2.Lerp(fullSplinePoints[startIndex] + fullSplineTangents[startIndex] * width * 0.5f,
        //                        fullSplinePoints[startIndex+1] + fullSplineTangents[startIndex+1] * width * 0.5f, startDelta), Color.white, new Vector2(0, 0));
        //vh.AddVert(Vector2.Lerp(fullSplinePoints[startIndex] - fullSplineTangents[startIndex] * width * 0.5f,
        //                        fullSplinePoints[startIndex + 1] - fullSplineTangents[startIndex + 1] * width * 0.5f, startDelta), Color.white, new Vector2(0, 1));


        float uvx = 0;
        for (int i = startIndex; i <= endIndex; i++) {
            Vector2 pi = fullSplinePoints[i];
            float l = (lastPos - pi).magnitude;

            uvx += l;
            Vector2 ct = fullSplineTangents[i];

            switch (type) {
                case Type.OneWay:
                    vh.AddVert(pi + ct * width * 0.5f, Color.white, new Vector2(uvx, 0));
                    vh.AddVert(pi - ct * width * 0.5f, Color.white, new Vector2(uvx, 1));
                    break;
                case Type.Bidirectional:
                    vh.AddVert(pi + ct * width * 0.5f, Color.white, new Vector2(uvx, 0));
                    vh.AddVert(pi - ct * width * 0.5f, Color.white, new Vector2(uvx, 1));
                    break;
                default:
                    break;
            }

            lastPos = pi;
        }
       // vh.AddVert(Vector2.Lerp(fullSplinePoints[endIndex] + fullSplineTangents[endIndex] * width * 0.5f,
       //                         fullSplinePoints[endIndex + 1] + fullSplineTangents[endIndex + 1] * width * 0.5f, endDelta), Color.white, new Vector2(uvx, 0));
       // vh.AddVert(Vector2.Lerp(fullSplinePoints[endIndex] - fullSplineTangents[endIndex] * width * 0.5f,
       //                         fullSplinePoints[endIndex + 1] - fullSplineTangents[endIndex + 1] * width * 0.5f, endDelta), Color.white, new Vector2(uvx, 1));



        for (int i = 0; i < endIndex - startIndex ; i++) {
            vh.AddTriangle(i * 2 + 0, i * 2 + 1, i * 2 + 2);
            vh.AddTriangle(i * 2 + 2, i * 2 + 1, i * 2 + 3);
        }
    }
}
