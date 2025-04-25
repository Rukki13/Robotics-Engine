using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EditAgvPosition : MonoBehaviour {
    public RectTransform moveHandle;
    public RectTransform agvTransform;

    public EditPositionPopup editPositionPopup;
    public EditMarkerPopup editMarkerPopup;

    private void LateUpdate() {
        if (agvTransform != null) {
            moveHandle.transform.localScale = Vector3.one  * (1 / moveHandle.parent.localScale.x);
        }
        transform.rotation = Quaternion.identity;
        if (moveHandle.gameObject.activeInHierarchy) {
            agvTransform.transform.position = moveHandle.transform.position;
            agvTransform.transform.rotation = moveHandle.transform.rotation;
        }
    }
    private void Update() {
        if (agvTransform != null) {
            moveHandle.transform.localScale = Vector3.one  * (1 / moveHandle.parent.localScale.x);
        }
        transform.rotation = Quaternion.identity;
        if (moveHandle.gameObject.activeInHierarchy) {
            agvTransform.transform.position = moveHandle.transform.position;
            agvTransform.transform.rotation = moveHandle.transform.rotation;
        }
    }
    AgvInfo info;
    public void StartEditPosition(RectTransform agvTrans, AgvInfo info) {
        this.info = info;
        if(AgvEditor.main != null) {
            AgvEditor.main.updatePosition = false;
        }
        moveHandle.gameObject.SetActive(true);
        gameObject.SetActive(true);
        agvTransform = agvTrans;
        moveHandle.position = agvTransform.transform.position;
        moveHandle.rotation = agvTransform.transform.rotation;
        agvTransform = agvTrans;

        moveHandle.SetSiblingIndex(99999);
    }
    AgvPreview currentPreview;
    public void StartEditPosition(AgvPreview agvPreview) {
        currentPreview = agvPreview;
        info = currentPreview.info;
        if (AgvEditor.main != null) {
            AgvEditor.main.updatePosition = false;
        }
        moveHandle.gameObject.SetActive(true);
        gameObject.SetActive(true);
        agvTransform = currentPreview.agvRect;
        moveHandle.position = agvTransform.transform.position;
        moveHandle.rotation = agvTransform.transform.rotation;

        moveHandle.SetSiblingIndex(99999);
    }

    public void Cancel() {
        if (AgvEditor.main != null) {
            AgvEditor.main.updatePosition = true;
        }
        agvTransform = null;
        gameObject.SetActive(false);
        moveHandle.gameObject.SetActive(false);
    }

    public void SetPosition() {
        if (AgvEditor.main != null) {
            AgvEditor.main.updatePosition = true;
        }
        gameObject.SetActive(false);
        moveHandle.gameObject.SetActive(false);
        AgvClient.main.StartCoroutine(AgvClient.main.SetLocalizationSeed(moveHandle.transform.localPosition, moveHandle.transform.rotation.eulerAngles.z + 90, null));
        agvTransform = null;
    }

    Vector2 lastMousePos = new Vector2();
    Vector2 startVector;
    float startRotation;

    public bool isRotation;
    public void BeginDragRotation() {
        Debug.Log("BeginDragRotation");
        MapEditor.main.mapView.enablePanZoom = false;
        startVector = (Input.mousePosition - moveHandle.transform.position).normalized;
        startRotation = moveHandle.rotation.eulerAngles.z;
        isRotation = true;
    }
    public void BeginDragTranslation() {
        Debug.Log("BeginDragTranslation");
        MapEditor.main.mapView.enablePanZoom = false;
        lastMousePos = Input.mousePosition;
        isRotation = false;
    }

    public void EndDrag() {
        MapEditor.main.mapView.enablePanZoom = true;
    }

    public void Drag() {

        if (isRotation) {
            float rotation = Vector2.SignedAngle(startVector, (Vector2)Input.mousePosition - (Vector2)moveHandle.transform.position);
            moveHandle.rotation = Quaternion.Euler(new Vector3(0, 0, startRotation + rotation));
        } else {
            Vector2 mouseDelta = (Vector2)Input.mousePosition - lastMousePos;
            moveHandle.position += (Vector3)mouseDelta;
            lastMousePos = Input.mousePosition;
        }


    }
}

