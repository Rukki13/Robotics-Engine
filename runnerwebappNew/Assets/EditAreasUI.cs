using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EditAreasUI : MonoBehaviour {

    public static EditAreasUI main;

    public RectTransform moveHandle;
    public PositionUI currentPosition;

    public EditPositionPopup editPositionPopup;
    public EditMarkerPopup editMarkerPopup;

    public AreaListitemUI arealistitemPrefab;
    public List<AreaListitemUI> areaListItems = new List<AreaListitemUI>();

    public RectTransform listContainer;

    public EditAreaUI editArea;

    private void Awake() {
        main = this;
    }
    private void Update() {
        //if (currentPosition != null) {
        //    moveHandle.transform.localScale = Vector3.one * (1 / moveHandle.parent.localScale.x);
        //
        //}
        //if (moveHandle.gameObject.activeInHierarchy) {
        //    currentPosition.transform.position = moveHandle.transform.position;
        //    currentPosition.transform.rotation = moveHandle.transform.rotation;
        //}
    }

  


    public void Show(bool show) {
        if (show) {
            gameObject.SetActive(true);

            for (int i = 0; i < areaListItems.Count; i++) {
                Destroy(areaListItems[i].gameObject);
            }
            areaListItems.Clear();
            Debug.LogError("TODO");
            //for (int i = 0; i < MapEditor.main.mapView.loadedMap.areas.Count; i++) {
            //    var l = Instantiate(arealistitemPrefab, listContainer);
            //    l.Initialize(MapEditor.main.mapView.loadedMap.areas[i]);
            //    areaListItems.Add(l);
            //}
        } else {
            currentPosition = null;
            gameObject.SetActive(false);
            for (int i = 0; i < areaListItems.Count; i++) {
                Destroy(areaListItems[i].gameObject);
            }
            areaListItems.Clear();
        }
    }

    public void CreateNewArea() {
        MapArea area = new MapArea();
        area.id = System.Guid.NewGuid().ToString();
        var l = Instantiate(arealistitemPrefab, listContainer);
        l.Initialize(area);
        areaListItems.Add(l);
        gameObject.SetActive(false);
        Debug.LogError("TODO");//MapEditor.main.mapView.loadedMap.areas.Add(area);


        //FindObjectOfType<EditAreaUI>(true).StartEdit(area);
    }

    public void StartMovePosition(PositionUI position) {
        moveHandle.transform.parent = position.transform.parent;
        moveHandle.gameObject.SetActive(true);
        gameObject.SetActive(true);
        currentPosition = position;
        moveHandle.position = currentPosition.transform.position;
        moveHandle.rotation = currentPosition.transform.rotation;
        currentPosition = position;

        moveHandle.SetSiblingIndex(99999);
    }

  


    public void Save() {
        gameObject.SetActive(false);
        moveHandle.gameObject.SetActive(false);
        currentPosition.position.x = moveHandle.localPosition.x;
        currentPosition.position.y = moveHandle.localPosition.y;
        currentPosition.position.r = moveHandle.rotation.eulerAngles.z;


        switch (currentPosition) {
            case MarkerUI markerUI:
                AgvClient.main.StartCoroutine(AgvClient.main.SaveMarker(markerUI.marker, delegate (bool netSuc, bool success) {
                    if (success) {
                        markerUI.Initialize(markerUI.marker);
                    }
                }));
                break;
            case PositionUI positionUI:
                AgvClient.main.StartCoroutine(AgvClient.main.SavePosition(positionUI.position, delegate (bool netSuc, bool success) {
                    if (success) {
                        positionUI.Initialize(positionUI.position);
                    }
                }));
                break;
            default:
                break;
        }


        currentPosition = null;
    }

    Vector2 lastMousePos = new Vector2();
    Vector2 startVector;
    float startRotation;

   
    public void BeginDragTranslation() {
        Debug.Log("BeginDragTranslation");
        MapEditor.main.mapView.enablePanZoom = false;
        lastMousePos = Input.mousePosition;
    }

    public void EndDrag() {
        MapEditor.main.mapView.enablePanZoom = true;
    }

    public void Drag() {
        
      
        Vector2 mouseDelta = (Vector2)Input.mousePosition - lastMousePos;
        moveHandle.position += (Vector3)mouseDelta;
        lastMousePos = Input.mousePosition;


    }
}

