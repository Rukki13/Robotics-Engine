using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class MapView : MonoBehaviour
{

    public Map loadedMap;

    public Texture2D mapTex;
    public RenderTexture mapTexture;

    public RawImage mapImage;
    public RectTransform origin;
    private System.Guid requestGuid;

    public bool enablePanZoom = true;
    public Vector2 viewCenter { get { return origin.InverseTransformPoint((transform as RectTransform).GetWorldRect().center); } }

    public AreaUI areaUIPrefab;
    public List<AreaUI> areasUI = new List<AreaUI>();
    public RectTransform areasContainer;

    public void Save() {
        loadedMap.SetMapTexture(mapTex);
        AgvClient.main.StartCoroutine(AgvClient.main.SaveMap(loadedMap,delegate(bool success) {
            if (success) {
                GeneralPopup.main.Show($"Saved", $"Saved map '{loadedMap.info.name}' successfully");
            } else {
                GeneralPopup.main.Show($"Error", $"Failed to save map '{loadedMap.info.name}'");
            }
        }));
    }

    private void Update() {
        Zoom();
    }
    public void ClearMap() {
        mapImage.gameObject.SetActive(false);

    }
    public void LoadMap(string mapId, FleetClient.Callback<Map> callback) {
        gameObject.SetActive(true);

        for (int i = 0; i < areasUI.Count; i++) {
            Destroy(areasUI[i].gameObject);
        }
        areasUI.Clear();

        mapImage.gameObject.SetActive(false);
        var localGuid = System.Guid.NewGuid();
        requestGuid = localGuid;
        StartCoroutine(AgvClient.main.GetMap(mapId, delegate (bool success, Map map) {
            if (localGuid == requestGuid) {
                LoadMap(map);
                FindObjectOfType<MapView3D>().LoadMap(map);
                Center();


                AgvClient.main.GetAreas(mapId, delegate (bool success, List<MapArea> areas) {
                    for (int i = 0; i < areas.Count; i++) {
                        var areaUI = Instantiate(areaUIPrefab, areasContainer);
                        areaUI.area = areas[i];
                        areasUI.Add(areaUI);
                    }
                });



                callback?.Invoke(map);
            }
        }));
    }

    public void LoadMap(Map map) {
        gameObject.SetActive(true);

        mapImage.gameObject.SetActive(true);
        loadedMap = map;
        mapTex = loadedMap.GetMapTexture();
        mapTexture = new RenderTexture(mapTex.width, mapTex.height, 0);
        mapTexture.filterMode = FilterMode.Point;
        //mapTexture.enableRandomWrite = true;
        mapTexture.useMipMap = true;
        mapTexture.autoGenerateMips = false;
        mapTexture.Create();

        Graphics.Blit(mapTex, mapTexture);
        mapTexture.GenerateMips();

        mapImage.texture = mapTexture;
        mapImage.SetNativeSize();
        mapImage.rectTransform.sizeDelta = loadedMap.info.size;
        mapImage.rectTransform.localPosition = map.info.offset;

        Center();
    }

    Vector3 touchStart;
    public float zoomOutMin = 1;
    public float zoomOutMax = 8;

    public bool fullscreen = false;

    public void ToggleFullscreen() {

        fullscreen = !fullscreen;
            var rectTransform = GetComponent<RectTransform>();
        if (fullscreen) {
            rectTransform.offsetMax = new Vector2(rectTransform.offsetMax.x, 0);
        } else {
            rectTransform.offsetMax = new Vector2(rectTransform.offsetMax.x, -200);

        }
    }
    public void ZoomIn() {
        float z = Mathf.Clamp(origin.localScale.x * 1.5f, 1, 100);
        origin.localScale = new Vector3(z,z, 0);
    }
    public void ZoomOut() {
        float z = Mathf.Clamp(origin.localScale.x * (1/1.5f), 1, 100);
        origin.localScale = new Vector3(z, z, 0);
    }
    // Update is called once per frame
    void Zoom() {
        //if (enablePanZoom) {

            //if (Input.touchCount == 2) {
            //    Touch touchZero = Input.GetTouch(0);
            //    Touch touchOne = Input.GetTouch(1);
            //
            //    Vector2 touchZeroPrevPos = touchZero.position - touchZero.deltaPosition;
            //    Vector2 touchOnePrevPos = touchOne.position - touchOne.deltaPosition;
            //
            //    float prevMagnitude = (touchZeroPrevPos - touchOnePrevPos).magnitude;
            //    float currentMagnitude = (touchZero.position - touchOne.position).magnitude;
            //
            //    float difference = currentMagnitude - prevMagnitude;
            //
            //    zoom(-difference * 0.0005f);
            //}

            Vector3[] corners = new Vector3[4];
            (transform as RectTransform).GetWorldCorners(corners);
            var rect = new Rect(new Vector2(corners[0].x, corners[0].y), corners[2] - corners[0]);
        if (rect.Contains(Input.mousePosition)) {
            zoom(Input.GetAxis("Mouse ScrollWheel") * 0.5f);

        }
        //}
    }
    public System.DateTime lastDrag;
    public void StartDrag() {
        lastDrag = System.DateTime.Now;
        touchStart = Input.mousePosition;
    }
   
    public void Pan() {
        lastDrag = System.DateTime.Now;
        if (enablePanZoom || Input.GetMouseButton(1)) {
            Vector3 direction = touchStart - Input.mousePosition;
            touchStart = Input.mousePosition;
           var pos = origin.localPosition - direction /  gameObject.transform.lossyScale.x;
            origin.localPosition = pos;
        }


    }

    private void LateUpdate() {
        // var pos = mapImage.gameObject.transform.localPosition;
        //pos.x = Mathf.Clamp(pos.x + loadedMap.info.size.x * mapImage.gameObject.transform.localScale.x / 2, -loadedMap.info.size.x * mapImage.gameObject.transform.localScale.x / 2, loadedMap.info.size.x * mapImage.gameObject.transform.localScale.x / 2) - loadedMap.info.size.x * mapImage.gameObject.transform.localScale.x / 2;
        //pos.y = Mathf.Clamp(pos.y + loadedMap.info.size.y * mapImage.gameObject.transform.localScale.x / 2, -loadedMap.info.size.y * mapImage.gameObject.transform.localScale.x / 2, loadedMap.info.size.y * mapImage.gameObject.transform.localScale.x / 2) - loadedMap.info.size.y * mapImage.gameObject.transform.localScale.x / 2;
        // mapImage.gameObject.transform.localPosition = pos;
        //var viewRect = (transform as RectTransform).GetWorldRect();
        //var mapRect = mapImage.rectTransform.GetWorldRect();
        //Debug.DrawLine(viewRect.center, mapRect.center);
        //Debug.DrawLine(viewRect.min, mapRect.min, Color.red);
    }

    void zoom(float increment) {
        float factor = Mathf.Clamp(origin.localScale.x * (1 + increment ), zoomOutMin, zoomOutMax);
        origin.position = ((origin.position - Input.mousePosition) / origin.localScale.x) * factor + Input.mousePosition;
        origin.localScale = new Vector3(factor, factor, 0);
    }

    public void Center() {

        origin.localScale = Vector3.one;

        var viewRect = (transform as RectTransform).GetWorldRect();
        //viewRect.y -= 13 * transform.lossyScale.y;
        //viewRect.height -= 13 * transform.lossyScale.y;
        var mapRect = mapImage.rectTransform.GetWorldRect();

        float zoom = Mathf.Min(viewRect.width / mapRect.width, viewRect.height / mapRect.height);
        zoom *= 0.8f;
        origin.localScale = new Vector3(zoom, zoom, 0);

        mapRect = mapImage.rectTransform.GetWorldRect();
        Vector2 offset = (mapRect.center - viewRect.center);
        
        origin.localPosition -= (Vector3)(offset / transform.lossyScale);
    }


    public void Close() {
        gameObject.SetActive(false);
    }

    private void OnDisable() {
        loadedMap = null;
        mapTex = null;
        for (int i = 0; i < areasUI.Count; i++) {
            Destroy(areasUI[i].gameObject);
        }
        areasUI.Clear();
    }

    public Material areasShader;
    //public void DrawAreas() {
    //    //var asdf = new EarClipping();
    //    //
    //    //Graphics.Blit(mapTex, mapTexture);
    //    //
    //    //var areaTex = RenderTexture.GetTemporary(mapTexture.descriptor);
    //    //try {
    //    //    for (int i = 0; i < loadedMap.areas.Count; i++) {
    //    //        RenderTexture.active = areaTex;
    //    //        GL.Clear(true, true, Color.clear);
    //    //
    //    //        var area = loadedMap.areas[i];
    //    //        //int _PointsCount;
    //    //        //float2[] _Points[1000];
    //    //        //float2 _Offset;
    //    //        //float2 _Size;
    //    //        //float4 _Color;
    //    //
    //    //        areasShader.SetInt("_PointsCount", area.points.Count);
    //    //        areasShader.SetVectorArray("_Points", area.points.Select(val => (Vector4)val).ToArray());
    //    //        areasShader.SetVector("_Offset", loadedMap.info.offset);
    //    //        areasShader.SetVector("_Size", loadedMap.info.size);
    //    //        areasShader.SetInt("_BitValue", 128);
    //    //        areasShader.SetTexture("_Buffer", mapTexture);
    //    //
    //    //        Graphics.Blit(mapTex, areaTex, areasShader, 0);
    //    //
    //    //        areasShader.SetTexture("_Area", areaTex);
    //    //
    //    //        Graphics.Blit(areaTex, mapTexture, areasShader, 1);
    //    //
    //    //        //asdf.SetupClipping(new Polygon(loadedMap.areas[i].points));
    //    //        //
    //    //        //var mesh = new Mesh();
    //    //        //mesh.vertices = loadedMap.areas[i].points.Select(val => (Vector3)val).ToArray();
    //    //        //mesh.triangles = asdf.Triangulate();
    //    //        //meshes.Add(mesh);
    //    //    }
    //    //} catch(Exception e) {
    //    //
    //    //    Debug.LogException(e);
    //    //} finally {
    //    //    RenderTexture.ReleaseTemporary(areaTex);
    //    //}
    //    //mapTexture.GenerateMips();
    //
    //}

}
