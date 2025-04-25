using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Linq;
public class EditMapWallsMenu : MonoBehaviour
{
    public TMP_Dropdown drawObject;
    public TMP_Dropdown drawType;
    public Slider radius;

    public RectTransform pencilIcon;
    public Material drawShader;

    public RenderTexture tempTex;
    public void StartEdit() {
        gameObject.SetActive(true);
        pencilIcon.gameObject.SetActive(true);
        MapEditor.main.mapView.enablePanZoom = false;
        drawObject.options.Clear();

        drawObject.options.Add(new TMP_Dropdown.OptionData("Walls"));

        var areaTypes = System.Enum.GetValues(typeof(MapAreaType)).OfType<MapAreaType>().ToArray();
        for (int i = 0; i < areaTypes.Length; i++) {
            drawObject.options.Add(new TMP_Dropdown.OptionData(areaTypes[i].ToString()));
        }
        tempTex = new RenderTexture(MapEditor.main.mapView.mapTexture);
    }

    private void Update() {
        var map = MapEditor.main.mapView.loadedMap;
        float pixelSize = (map.info.size.x / map.info.resolution.x);
        var tex = MapEditor.main.mapView.mapTexture;

        float currentRadius = pixelSize * 0.5f + Mathf.Pow(radius.value, 2) * pixelSize * 10;
        pencilIcon.localScale = Vector3.one * currentRadius * 2;
        pencilIcon.position = (Vector2)Input.mousePosition;
    }
    public void Draw() {
        if (gameObject.activeSelf) {
            var map = MapEditor.main.mapView.loadedMap;
            float pixelSize = (map.info.size.x / map.info.resolution.x);
            var tex = MapEditor.main.mapView.mapTexture;

            float currentRadius = pixelSize * 0.5f + Mathf.Pow(radius.value, 2) * pixelSize * 10;

           

            if (Input.GetMouseButton(0)) {
                if(drawObject.value == 0) {
                    //walls
                    drawShader.SetInt("_DrawChannel", 0);
                    drawShader.SetFloat("_Value", drawType.value);
                } else {
                    var areaType = System.Enum.GetValues(typeof(MapAreaType)).OfType<MapAreaType>().ToArray()[drawObject.value -1];
                    drawShader.SetInt("_DrawChannel", 2);
                    drawShader.SetFloat("_Value", drawType.value);
                    drawShader.SetInt("_DrawBit", ((int)areaType));//
                }


                drawShader.SetVector("_Pos", pencilIcon.localPosition / pixelSize);
                drawShader.SetFloat("_Radius", currentRadius / pixelSize);
                drawShader.SetTexture("_MainTex", tex);
                drawShader.SetVector("_Dim", new Vector2(tex.width, tex.height));
                Graphics.Blit(tex, tempTex, drawShader);
                Graphics.Blit(tempTex, tex);
                tex.GenerateMips();

            }
        }
      
    }
    public void EndEdit() {
        gameObject.SetActive(false);
        pencilIcon.gameObject.SetActive(false);
        MapEditor.main.mapView.enablePanZoom = true;
    }

}
