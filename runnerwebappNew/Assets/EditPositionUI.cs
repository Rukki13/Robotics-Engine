using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EditPositionUI : MonoBehaviour
{
    public RectTransform moveHandle;
    public PositionUI currentPosition;

    public EditPositionPopup editPositionPopup;
    public EditMarkerPopup editMarkerPopup;

    private void Update() {
        if (currentPosition != null) {
            moveHandle.transform.localScale = Vector3.one * (1 / moveHandle.parent.lossyScale.x);

        }
        if (moveHandle.gameObject.activeInHierarchy) {
            currentPosition.transform.position = moveHandle.transform.position;
            currentPosition.transform.rotation = moveHandle.transform.rotation;
        }
    }
    private void LateUpdate() {
        transform.rotation = Quaternion.identity;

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

    public void Edit() {
        switch (currentPosition) {
            case MarkerUI markerUI:
                editMarkerPopup.StartEdit(markerUI);
                break;
            case PositionUI positionUI:
                editPositionPopup.StartEdit(positionUI);
                break;
            default:
                break;
        }
        currentPosition = null;
        gameObject.SetActive(false);
        moveHandle.gameObject.SetActive(false);
    }
    public void Cancel() {
        currentPosition.Initialize(currentPosition.position);
        currentPosition = null;
        gameObject.SetActive(false);
        moveHandle.gameObject.SetActive(false);
    }

    public void Save() {
        gameObject.SetActive(false);
        moveHandle.gameObject.SetActive(false);
        currentPosition.position.x = moveHandle.localPosition.x;
        currentPosition.position.y = moveHandle.localPosition.y;
        currentPosition.position.r = moveHandle.rotation.eulerAngles.z;


        switch (currentPosition) {
            case MarkerUI markerUI:
                AgvClient.main.StartCoroutine(AgvClient.main.SaveMarker(markerUI.marker, delegate (bool success, bool successSave) {
                    if (success) {
                        markerUI.Initialize(markerUI.marker);
                    }
                }));
                break;
            case PositionUI positionUI:
                AgvClient.main.StartCoroutine(AgvClient.main.SavePosition(positionUI.position, delegate (bool success, bool successSave) {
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

