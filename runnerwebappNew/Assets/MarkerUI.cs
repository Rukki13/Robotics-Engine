using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
public class MarkerUI : PositionUI {
    public MapMarker marker;
    public List<Sprite> markerIcons;
    public RectTransform offsetPos;
    public RectTransform entryPosition;
    public Image line;
    public void Initialize(MapMarker marker) {
        this.position = marker;
        this.marker = marker;
        GetComponent<Image>().sprite = markerIcons[(int)marker.markerType];
        gameObject.transform.localPosition = new Vector3(marker.x, marker.y, 0);
        gameObject.transform.rotation = Quaternion.Euler(new Vector3(0, 0, marker.r));
        label.text = marker.name;
        offsetPos.localPosition = (Vector3)marker.offsetTranslation;
        offsetPos.localRotation = Quaternion.Euler(0, 0, marker.offsetRotation);
        entryPosition.localPosition = marker.entryPos;
        line.transform.localPosition = (entryPosition.localPosition + offsetPos.localPosition) / 2;
        Vector3 dif = entryPosition.localPosition - offsetPos.localPosition;
        line.rectTransform.sizeDelta = new Vector3(0.3f, dif.magnitude);
        line.rectTransform.localRotation = Quaternion.Euler(new Vector3(0, 0, Vector2.SignedAngle(Vector2.up, -dif)));//Quaternion.Euler(new Vector3(0, 0, 180 * Mathf.Atan(dif.y / dif.x) / Mathf.PI)); //
    }

    private void Update() {
        label.transform.rotation = Quaternion.Euler(0, 0, 0);
      
    }
}
