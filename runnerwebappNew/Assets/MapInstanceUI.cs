using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using UnityEngine.UI;

public class MapInstanceUI : MonoBehaviour {
    public TMPro.TMP_Text nametext;
    public string mapId;
    public RawImage previewImage;
    public void Initialize(MapInfo mapInfo) {
        nametext.text = mapInfo.name;
        mapId = mapInfo.id;
    }


    public void OnClick() {
        MapEditor.main.LoadMap(mapId);
    }
    // Start is called before the first frame update
    void Start() {

    }

    // Update is called once per frame
    void Update() {

    }
}
