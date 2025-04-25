using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR;
using static UnityEngine.UI.Image;
public class MapView3D : MonoBehaviour
{
    public Map loadedMap;

    public Transform mapOrigin;
    public Transform mapQuad;
    public Camera mapCamera;
    public Texture2D mapTex;
    public RawImage viewImage;
    public RenderTexture viewTex;


    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        Vector2Int viewSize = Vector2Int.RoundToInt(viewImage.rectTransform.GetWorldRect().size);
        if(viewTex == null || viewSize != new Vector2Int(viewTex.width, viewTex.height)) {
            if(viewTex != null) {
                Destroy(viewTex);
            }
            viewTex = new RenderTexture(viewSize.x, viewSize.y, 24);
            viewImage.texture = viewTex;
            mapCamera.targetTexture = viewTex;
        }
        Zoom();
    }
   

    public void LoadMap(Map map) {
        gameObject.SetActive(true);

        mapOrigin.gameObject.SetActive(true);
        loadedMap = map;
        mapTex = loadedMap.GetMapTexture();
        mapTex.anisoLevel = 0;
        mapTex.filterMode = FilterMode.Point;

        mapQuad.GetComponent<MeshRenderer>().material.mainTexture = mapTex;
        mapQuad.localScale = new Vector3(map.info.size.x, 1, map.info.size.y);
        mapQuad.localPosition = new Vector3(map.info.offset.x, 0, map.info.offset.y);
        CenterMap();
    }
    public void CenterMap() {
        mapCamera.orthographicSize = Mathf.Max(loadedMap.info.size.x, loadedMap.info.size.y) * 0.5f;
        mapCamera.transform.position = new Vector3(loadedMap.info.offset.x + loadedMap.info.size.x * 0.5f, 1, loadedMap.info.offset.y + loadedMap.info.size.y * 0.5f);
    }

    public void ZoomIn() {
       
        mapCamera.orthographicSize = Mathf.Clamp(mapCamera.orthographicSize * 1.5f, 1, 100);
    }
    public void ZoomOut() {
        mapCamera.orthographicSize = Mathf.Clamp(mapCamera.orthographicSize / 1.5f, 1, 100);
    }
    // Update is called once per frame
    void Zoom() {
        Vector3[] corners = new Vector3[4];
        (transform as RectTransform).GetWorldCorners(corners);
        var rect = viewImage.rectTransform.GetWorldRect();
        Vector2Int viewSize = Vector2Int.RoundToInt(rect.size);

        if (rect.Contains(Input.mousePosition)) {
            float increment =- Input.GetAxis("Mouse ScrollWheel") * 0.5f;
            float factor = Mathf.Clamp(mapCamera.orthographicSize * (1 + increment), 1, 100);
            //mapCamera.transform.position = ((mapCamera.transform.position - mapCamera.ScreenToWorldPoint(Input.mousePosition))) * increment + mapCamera.transform.position;
            //mapCamera.orthographicSize = factor;
            var p1 = MouseGroundCollision(Input.mousePosition - new Vector3(rect.x, rect.y));
            mapCamera.orthographicSize = factor;
            mapCamera.transform.position += ((p1 - MouseGroundCollision(Input.mousePosition - new Vector3(rect.x, rect.y)))) ;
        }
    }

    Vector3 MouseGroundCollision(Vector2 screenPoint) {
        var ray = mapCamera.ScreenPointToRay(screenPoint);
        if (new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float hit)) {
            return ray.origin + ray.direction * hit;
        }
        return new Vector3();
    }
   
    public System.DateTime lastDrag;
    public void StartDrag() {
        lastDrag = System.DateTime.Now;
        var rect = viewImage.rectTransform.GetWorldRect();

        touchStart = MouseGroundCollision(Input.mousePosition - new Vector3(rect.x, rect.y));
    }
    bool enablePanZoom = true;
    Vector3 touchStart;
    public void Pan() {
        var rect = viewImage.rectTransform.GetWorldRect();
        Vector2Int viewSize = Vector2Int.RoundToInt(rect.size);
        lastDrag = System.DateTime.Now;
        if (enablePanZoom || Input.GetMouseButton(1)) {
            Vector3 direction = (touchStart - MouseGroundCollision(Input.mousePosition - new Vector3(rect.x, rect.y))) ;
            //direction.x = -direction.x / viewSize.x;
            //direction.z = -direction.z / viewSize.z;
            //direction.y = 0;
            direction.y = 0;
            mapCamera.transform.position = mapCamera.transform.position + (direction) ;
            touchStart = MouseGroundCollision(Input.mousePosition - new Vector3(rect.x, rect.y));
        }


    }

}
