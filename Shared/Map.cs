using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
[System.Flags]
public enum MapAreaType {
    None,
    SpeedLimit = 1<<0,
    Forbidden = 1<<1,
    Critical = 1<<2,
}

[System.Serializable]
public class MapArea {

    public string id;
    public string mapId;
    public string name;
    public MapAreaType type;
    public List<Vector2> points = new List<Vector2>();

    public static Dictionary<MapAreaType, Color> colorCodes = new Dictionary<MapAreaType, Color>() { 
        { MapAreaType.SpeedLimit, Color.yellow },
        { MapAreaType.Forbidden, Color.red },
        { MapAreaType.Critical, Color.magenta },
    };


    public bool ContainsPoint(Vector2 point) {
        if (points == null || points.Count < 3)
            return false;

        bool isInside = false;
        int vertexCount = points.Count;

        for (int i = 0, j = vertexCount - 1; i < vertexCount; j = i++) {
            if (((points[i].y > point.y) != (points[j].y > point.y)) &&
                (point.x < (points[j].x - points[i].x) * (point.y - points[i].y) / (points[j].y - points[i].y) + points[i].x)) {
                isInside = !isInside;
            }
        }

        return isInside;
    }

}
[Serializable]
public class ImportData {
    public Map map;
    public List<MapMarker> markers = new List<MapMarker>();
    public List<MapPosition> positions = new List<MapPosition>();
}

[System.Serializable]
public class Map {

    

    public MapInfo info = new MapInfo();
   
    public string base64Map;


    public Texture2D GetMapTexture(bool mipMaps = true) {
        var mapTex = new Texture2D(1, 1, TextureFormat.RGBA32,mipMaps , true);
        mapTex.filterMode = FilterMode.Point;
        mapTex.LoadImage(System.Convert.FromBase64String(base64Map));
        return mapTex;
    }

    public void SetMapTexture(Texture2D mapTex) {
        base64Map = System.Convert.ToBase64String(mapTex.EncodeToPNG());
    }

    public static Map GetPlaceholder() {
        Map placeholdermap = new Map();

        placeholdermap.base64Map = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAAC0lEQVQIW2P4DwQACfsD/Z8fLAAAAAAASUVORK5CYII=";
        placeholdermap.info = new MapInfo() { id = "Placeholdermap", name = "Placeholder", offset = Vector2.zero, resolution = Vector2Int.one, size = Vector2Int.one };
        return placeholdermap;
    }


    public uint mapVersion;

    public bool CheckMappingVersionUpdate() {
        bool changes = false;
        
        if (mapVersion == 0) {
            Debug.Log($"Updating Map {info.id} from version 0 to 1!");
            var tex = GetMapTexture();
            tex.SetPixels32(tex.GetPixels32().Select(val => new Color32(val.r, 0, 0, 1)).ToArray());
            tex.Apply();
            SetMapTexture(tex);
            mapVersion = 1;
            changes = true;
        }
        if (mapVersion == 1) {
            Debug.Log($"Updating Map {info.id} from version 1 to 2!");
            var tex = GetMapTexture();
            tex.SetPixels32(tex.GetPixels32().Select(val => new Color32((byte)(255 - val.r), val.g, val.b, val.a)).ToArray());
            tex.Apply();
            SetMapTexture(tex);
            mapVersion = 2;
            changes = true;
        }


        return changes;
    }


  
}


