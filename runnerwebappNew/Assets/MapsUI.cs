using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class MapsUI : MonoBehaviour {
    public static MapsUI main;
    public MapInstanceUI mapInstancePrefab;
    public List<MapInstanceUI> mapsList;

    public Transform listContainer;

    private void Awake() {
        main = this;
    }

    private void OnEnable() {

        FleetClient.main.GetMapInfos(delegate (List<MapInfo> mapInfos) {
            for (int i = 0; i < mapInfos.Count; i++) {
                var current = Instantiate(mapInstancePrefab, listContainer);
                current.Initialize(mapInfos[i]);
                mapsList.Add(current);
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(listContainer as RectTransform);

            FleetClient.main.GetMapPreviews(delegate (List<MapPreview> previews) {
                for (int i = 0; i < mapsList.Count; i++) {
                    var mapUI = mapsList[i];
                    for (int j = 0; j < previews.Count; j++) {
                        var preview = previews[j];
                        if (preview.name == mapUI.nametext.text) {
                            var tex = new Texture2D(1, 1);
                            tex.LoadImage(System.Convert.FromBase64String(preview.mapImageBase64));
                            tex.Apply();
                            mapUI.previewImage.texture = tex;
                        }
                    }
                }
            });
        });
        
       
    }
    private void OnDisable() {
        for (int i = 0; i < mapsList.Count; i++) {
            Destroy(mapsList[i].gameObject);
        }
        mapsList.Clear();
    }


    public void Update() {


    }



}
