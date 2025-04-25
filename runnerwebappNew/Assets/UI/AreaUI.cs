using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Linq;

[RequireComponent(typeof(CanvasRenderer))]
public class AreaUI : MaskableGraphic //could extend Graphic if you don't need it maskable
{
    public Texture texture;
    public MapArea area;
    public TMPro.TMP_Text nameText;
    public override Texture mainTexture {
        get { return texture; }
    }
    private void Update() {
        nameText.text = area.name;
        nameText.transform.localPosition = new Vector3(area.points.Average(val => val.x), area.points.Average(val => val.y),0);
    }


    //if you set the texture from code, make sure to call this.SetMaterialDirty();
    //if you want to force the vertices to be redrawn, call this.SetVerticesDirty();

    protected override void OnPopulateMesh(VertexHelper vh) {
        if (area.points.Count > 2) {
            var p = new Polygon(area.points);
            EarClipping clipping = new EarClipping();
            clipping.SetupClipping(p);
            var indices = clipping.Triangulate();

            var color32 = (Color32)color;

            vh.Clear();
            for (int i = 0; i < area.points.Count; i++) {
                vh.AddVert(area.points[i], color32, area.points[i]);
            }
            for (int i = 0; i < indices.Length; i += 3) {
                vh.AddTriangle(indices[0 + i], indices[1 + i], indices[2 + i]);

            }
        }else {
            vh.Clear();
        }
    }


}