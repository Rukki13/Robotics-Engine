using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public class PathUI : MaskableGraphic //could extend Graphic if you don't need it maskable
{
    public MapPath path;
    public PositionUI p0;
    public PositionUI p1;
    public RectTransform center;


    public Texture texture;

    public override Texture mainTexture {
        get { return texture; }
    }

    public Color fwdColor;
    public Color bwdColor;

    public void Initialize(List<PositionUI> mapPositions) {
        p0 = mapPositions.FirstOrDefault(val => val.position.guid == path.p0);
        p1 = mapPositions.FirstOrDefault(val => val.position.guid == path.p1);
    }

    public void Update() {
        this.SetVerticesDirty();
    }

    //if you set the texture from code, make sure to call this.SetMaterialDirty();
    //if you want to force the vertices to be redrawn, call this.SetVerticesDirty();

    public void OnClick() {
        if(FindObjectOfType<EditPathUI>(false) == null) {
            FindObjectOfType<EditPathUI>(true).StartEditPath(this);
        }
    }

    protected override void OnPopulateMesh(VertexHelper vh) {

        var color32 = path.forward ? (Color32)fwdColor : (Color32)bwdColor;

        vh.Clear();

        if (p0 == null || p1 == null) { return; }

      

        Vector2 position0 = new Vector2(p0.transform.localPosition.x, p0.transform.localPosition.y);
        Vector2 position1 = new Vector2(p1.transform.localPosition.x, p1.transform.localPosition.y);





        float length = (position0- position1).magnitude;
       


        //vh.AddVert(position0 - (Vector2)p0.transform.right * 0.1f, color32, new Vector2(0, 0));
        //vh.AddVert(position0 + (Vector2)p0.transform.right * 0.1f, color32, new Vector2(0, 1));

        int segments = Mathf.CeilToInt(length / 0.1f) +1;
        Vector2 lastPos = position0 - (Vector2)p0.transform.up;
        float uvx = 0;
        for (int i = 0; i <= segments; i++) {
            Vector2 pi = GetPointBicubic(path.forward ? (i / (float)segments) : ( 1- i / (float)segments), position0, position0 + (Vector2)p0.transform.up * length * 0.5f * (path.forward ? 1 : -1), position1 - (Vector2)p1.transform.up * length * 0.5f * (path.forward ? 1 : -1), position1);
            float l = (lastPos - pi).magnitude;

            uvx+= l * 5;
            Vector2 cn = (pi - lastPos).normalized;
            Vector2 ct = new Vector2(cn.y, -cn.x);
            vh.AddVert(pi + ct * 0.1f, color32, new Vector2(uvx, 0));
            vh.AddVert(pi - ct * 0.1f, color32, new Vector2(uvx, 1));
            lastPos = pi;
        }

       

        
        for (int i = 0; i < segments; i++) {
            vh.AddTriangle(i * 2 + 0, i * 2 + 1,i * 2 + 2);
            vh.AddTriangle(i * 2 + 2, i * 2 + 1,i * 2 + 3);
        }

        center.localPosition = GetPointBicubic(0.5f, position0, position0 + (Vector2)p0.transform.up * length * 0.5f * (path.forward ? 1 : -1), position1 - (Vector2)p1.transform.up * length * 0.5f * (path.forward ? 1 : -1), position1);

    }

    private Vector2 GetPointBicubic(float t, Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3) {
        float cx = 3 * (p1.x - p0.x);
        float cy = 3 * (p1.y - p0.y);
        float bx = 3 * (p2.x - p1.x) - cx;
        float by = 3 * (p2.y - p1.y) - cy;
        float ax = p3.x - p0.x - cx - bx;
        float ay = p3.y - p0.y - cy - by;
        float Cube = t * t * t;
        float Square = t * t;

        float resX = (ax * Cube) + (bx * Square) + (cx * t) + p0.x;
        float resY = (ay * Cube) + (by * Square) + (cy * t) + p0.y;

        return new Vector2(resX, resY);
    }

   
}