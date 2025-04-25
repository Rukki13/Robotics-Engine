using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Joystick : MonoBehaviour
{

    public Vector2 inputValue;
    public Vector2 startMousePos;

    public bool dragging;

    public RectTransform handle;
    public Vector2 asdf;

    public void OnDrag() {
        if (!dragging) {
            dragging = true;
            startMousePos = new Vector2(Input.mousePosition.x, Input.mousePosition.y - Screen.height) / gameObject.GetComponentInParent<Canvas>().scaleFactor;
        }
        Vector2 mp = new Vector2(Input.mousePosition.x, Input.mousePosition.y - Screen.height) / gameObject.GetComponentInParent<Canvas>().scaleFactor;
        Vector2 relPos = (mp - startMousePos);
        asdf = relPos;
        inputValue = (relPos) / ((transform as RectTransform).sizeDelta * 0.5f) ;
        inputValue = inputValue.magnitude > 1 ? inputValue.normalized : inputValue;
        handle.anchoredPosition = inputValue * ((transform as RectTransform).sizeDelta * 0.5f);
    }

    public void OnEndDrag() {
        dragging = false;

        inputValue = Vector2.zero;
        handle.anchoredPosition =Vector2.zero;

    }
}
