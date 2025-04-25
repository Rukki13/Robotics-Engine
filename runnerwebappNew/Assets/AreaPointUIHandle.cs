using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AreaPointUIHandle : MonoBehaviour
{
    private static AreaPointUIHandle _main;
    public static AreaPointUIHandle main {
        get {
            if (_main == null) {
                _main = FindObjectOfType<AreaPointUIHandle>(true);
            }

            return _main;
        }
    }

    public AreaPointUI selected;

    public void Select(AreaPointUI p) {
        selected = p;
        gameObject.SetActive(true);
        transform.parent = selected.transform.parent;
        transform.position = selected.transform.position;
        transform.SetSiblingIndex(transform.parent.childCount);

    }
    private void LateUpdate() {
        transform.localScale = Vector3.one * (1 / transform.parent.lossyScale.x);
    }
    public void OnDrag() {


    }


    public void LooseFocus() {
        if((System.DateTime.Now - GetComponentInParent<MapView>().lastDrag).TotalSeconds > 0.3f) {
            gameObject.SetActive(false);
        }
    }

    Vector2 lastMousePos = new Vector2();
    Vector2 startVector;
    float startRotation;

    public bool isRotation;
   
    public void BeginDrag() {
        //MapEditor.main.mapView.enablePanZoom = false;
        lastMousePos = Input.mousePosition;
        isRotation = false;
    }

    public void EndDrag() {
        //MapEditor.main.mapView.enablePanZoom = true;
    }

    public void Drag() {
        Vector2 mouseDelta = (Vector2)Input.mousePosition - lastMousePos;
        transform.position += (Vector3)mouseDelta;
        lastMousePos = Input.mousePosition;
        selected.transform.position = transform.position;
    }



    public void DeletePoint() {
        EditAreaUI.main.DeletePoint(selected);
        gameObject.SetActive(false);
    }

    private void OnDisable() {
        gameObject.SetActive(false);
        selected = null;
    }
}
