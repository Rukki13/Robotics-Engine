using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using System.Linq;
public class EditMarkerPopup : EditPositionPopup {
   
    public TMP_Dropdown markerType;
    public TMP_InputField offsetX;
    public TMP_InputField offsetY;
    public TMP_InputField offsetR;
    public TMP_InputField entryX;
    public TMP_InputField entryY;

    public MarkerUI currentMarker { get { return (MarkerUI)currentPosition; } }


    private void OnDisable() {
        currentPosition = null;
    }


    public void StartEdit(MarkerUI marker) {
        base.StartEdit(marker);
       
        offsetX.text = currentMarker.marker.offsetTranslation.x.ToString();
        offsetY.text = currentMarker.marker.offsetTranslation.y.ToString();
        offsetR.text = currentMarker.marker.offsetRotation.ToString();
        markerType.options = System.Enum.GetNames(typeof(MapMarkerType)).Select(val => new TMP_Dropdown.OptionData(val)).ToList();
        markerType.value = (int)marker.marker.markerType;
        entryX.text = currentMarker.marker.entryPos.x.ToString();
        entryY.text = currentMarker.marker.entryPos.y.ToString();
    }

    public override void Save() {
        currentMarker.marker.markerType = (MapMarkerType)System.Enum.Parse(typeof(MapMarkerType), markerType.options[markerType.value].text);
        currentMarker.marker.offsetTranslation.x = float.Parse(offsetX.text);
        currentMarker.marker.offsetTranslation.y = float.Parse(offsetY.text);
        currentMarker.marker.offsetRotation = float.Parse(offsetR.text);
        currentMarker.marker.entryPos.x = float.Parse(entryX.text);
        currentMarker.marker.entryPos.y = float.Parse(entryY.text);
        base.Save();
    }
    protected override void SetSnap(AgvRealtimeInfo toSnap) {
        float.TryParse(offsetR.text, out float or);
        rotation.text = (toSnap.mapRotation - or).ToString();
        Vector2 pos = toSnap.mapPosition;
        Vector2 offs = new Vector2();
        float.TryParse(offsetX.text, out offs.x);
        float.TryParse(offsetY.text, out offs.y);
        offs = (Vector2)(Quaternion.Euler(0, 0, toSnap.mapRotation) * -offs);
        pos += offs;
        x.text = pos.x.ToString();
        y.text = pos.y.ToString();
    }






}
