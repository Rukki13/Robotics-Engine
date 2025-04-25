using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class EditAreaUI : MonoBehaviour
{
    private static EditAreaUI _main;
    public static EditAreaUI main {
        get {
            if (_main == null) {
                _main = FindObjectOfType<EditAreaUI>(true);
            }

            return _main;
        }
    }

    public RectTransform linessContainer;
    public RectTransform pointsContainer;




    public AreaUI current;
    public AreaUI areaUIPrefab;
    public AreaPointUI pointPrefab;
    public AreaLineUI linePrefab;
    public MapArea areaBackup;

    public TMPro.TMP_InputField nameInput;

    public List<AreaPointUI> points = new List<AreaPointUI>();
    public List<AreaLineUI> lines = new List<AreaLineUI>();

    public Transform testTransform;
    private void Update() {
        current.area.points = points.Select(val => (Vector2)val.transform.localPosition).ToList();
        current.SetVerticesDirty();
        current.area.name = nameInput.text;
    }
    public void Initialize(AreaUI area) {
        this.current = area;
        for (int i = 0; i < current.area.points.Count; i++) {
            var p = Instantiate(pointPrefab, pointsContainer);
            p.Initialize(current.area.points[i]);
            points.Add(p);
        }
        RedoLines();
        
    }


    public void OnMapClick() {
        if(gameObject.activeSelf && current != null && points.Count < 3) {
            AddPoint(FindObjectOfType<MapView>().origin.worldToLocalMatrix.MultiplyPoint(Input.mousePosition));
        }
        if (!gameObject.activeSelf) {
            var areas = FindObjectOfType<MapView>().areasUI;
            for (int i = 0; i < areas.Count; i++) {
                if (areas[i].area.ContainsPoint(FindObjectOfType<MapView>().origin.worldToLocalMatrix.MultiplyPoint(Input.mousePosition))) {
                    StartEdit(areas[i]);
                    break;
                }
            }
        }

    }

    public void RedoLines() {
        for (int i = 0; i < lines.Count; i++) {
            Destroy(lines[i].gameObject);
        }
        lines.Clear();
        for (int i = 0; i < points.Count; i++) {
            var ip = (i + 1) % points.Count;
            var l = Instantiate(linePrefab, linessContainer);
            l.Initialize(points[i], points[ip]);
            lines.Add(l);
        }
    }

    public void DeletePoint(AreaPointUI point) {

        points.Remove(point);
        Destroy(point.gameObject);
        AreaPointUIHandle.main.gameObject.SetActive(false);
        RedoLines();
    }
    public void AddPoint(Vector2 pos) {
        var p = Instantiate(pointPrefab, pointsContainer);
        p.Initialize(pos);
        points.Add(p);
        RedoLines();

        AreaPointUIHandle.main.Select(p);
    }

    public void AddPoint(AreaLineUI onLine, Vector2 pos) {
        var p = Instantiate(pointPrefab, pointsContainer);

        int p0i = onLine.p0.transform.GetSiblingIndex();
        int p1i = onLine.p1.transform.GetSiblingIndex();
        if (Mathf.Abs(p0i - p1i) > 1) {

            p.transform.SetSiblingIndex(Mathf.Max(p0i, p1i) +1);
            points.Insert(Mathf.Max(p0i, p1i) + 1, p);
        } else {                                 
            p.transform.SetSiblingIndex(Mathf.Min(p0i, p1i) + 1);
            points.Insert(Mathf.Min(p0i, p1i) + 1, p);
        }
        p.Initialize(pos);
        
        RedoLines();
        AreaPointUIHandle.main.Select(p);

    }

    //
    //bool GetLineIntersection(Vector2 p0, Vector2 direction, Vector2 p2, Vector2 p3)
    //     {
    //         //return length(p0 - Vector2(1, 1)) < 1;
    //
    //         Vector2 P = p2;
    //         Vector2 R = p3 - p2;
    //         Vector2 Q = p0;
    //         Vector2 S = direction;
    //
    //         Vector2 N = new Vector2(S.y, -S.x);
    //         float t = Vector2.Dot(Q - P, N) / Vector2.Dot(R, N);
    //
    //         if (t >= 0.0 && t <= 1.0) {
    //             return Vector2.Dot((P + R * t) - p0, direction) > 0;
    //         }
    //         return false;
    //         //return Vector2(-1.0);
    //     }
    //
    //
    //public bool DEBUG_CHECK;
    //public int intersectionsCount;
    //
    //
    //private void Update() {
    //    DEBUG_CHECK = false;
    //     intersectionsCount = 0;
    //    Vector2 mp = MapEditor.main.mapView.origin.worldToLocalMatrix.MultiplyPoint(Input.mousePosition);
    //    for (int i = 0; i < points.Count; i++) {
    //        Vector2 p0 = points[i].transform.localPosition;
    //        Vector2 p1 = points[(i + 1) % points.Count].transform.localPosition;
    //        if (GetLineIntersection(mp, Vector2.up, p0, p1)) {
    //            intersectionsCount++;
    //        }
    //    }
    //
    //
    //
    //
    //    DEBUG_CHECK = intersectionsCount % 2 == 1;
    //}
    public void StartEditNew() {
        var p = Instantiate(areaUIPrefab, MapEditor.main.mapView.origin);
        p.area = new MapArea() { id = Guid.NewGuid().ToString(), mapId = MapEditor.main.mapView.loadedMap.info.id, name = "New Area" };
        StartEdit(p);
    }
    public void StartEdit(AreaUI area) {
        this.current = area;
        areaBackup = JsonUtility.FromJson<MapArea>(JsonUtility.ToJson(area.area));
        nameInput.text = area.area.name;
        gameObject.SetActive(true);
        Initialize(area);
    }

    public void Cancel() {
        current.area = areaBackup;
        current.SetVerticesDirty();
        gameObject.SetActive(false);
        EditAreasUI.main.gameObject.SetActive(true);

    }
    public void Apply() {
        AgvClient.main.StartCoroutine(AgvClient.main.SaveArea(current.area, delegate (bool netSuc, bool success) {
        gameObject.SetActive(false);

        }));
    }

    public void Delete() {
        //MapEditor.main.mapView.loadedMap.areas.Remove(area);
        Debug.LogError("TODO");
        AgvClient.main.StartCoroutine(AgvClient.main.DeleteArea(current.area,  delegate (bool netSuc, bool success) {
            gameObject.SetActive(false);
            var areaUI = MapEditor.main.mapView.areasUI.First(val => val.area.id == current.area.id);
            MapEditor.main.mapView.areasUI.Remove(areaUI);
            Destroy(areaUI.gameObject);
        }));
    }

    private void OnDisable() {
        AreaPointUIHandle.main.gameObject.SetActive(false);
        current = null;
        for (int i = 0; i < points.Count; i++) {
            Destroy(points[i].gameObject);
        }
        for (int i = 0; i < lines.Count; i++) {
            Destroy(lines[i].gameObject);
        }
        lines.Clear();
        points.Clear();
    }










}
