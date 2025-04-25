using Navigation;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

public class MapManager : MonoBehaviour
{

    public static MapManager _main;
    public static MapManager main { get { if (_main == null) { _main = GameObject.FindObjectOfType<MapManager>(); } return _main; } set { _main = value; } }


    public List<Map> maps;
    public List<MapPath> paths;
    public List<MapPosition> positions;
    public List<MapMarker> markers;
    public List<MapArea> areas;

    public List<string> missionNames;
    string persistentDataPath;
    public string dataPath;
    private void Awake() {
        _main = this;
    }
    private void Start() {
        _main = this;
    }

    [Serializable]
    public class MapPositionWrapper {
        public List<MapPosition> positions = new List<MapPosition>();
    }
    [Serializable]
    public class MapPathWrapper {
        public List<MapPath> paths = new List<MapPath>();
    }
    [Serializable]
    public class MapAreaWrapper {
        public List<MapArea> areas = new List<MapArea>();
    }
    [Serializable]
    public class MapMarkerWrapper {
        public List<MapMarker> markers = new List<MapMarker>();
    }
    public IEnumerator Initialize() {
        Application.targetFrameRate = 30;
        _main = this;
        persistentDataPath = Application.persistentDataPath;
        dataPath = Application.persistentDataPath + "/Data";
        if (!Directory.Exists(dataPath)) {
            Directory.CreateDirectory(dataPath);
        }
        

        if (!Directory.Exists(dataPath + "/Maps/")) {
            Directory.CreateDirectory(dataPath + "/Maps/");
        }
        maps = new List<Map>();
        var mapPaths = Directory.GetFiles(dataPath + "/Maps/", "*.map");
        for (int i = 0; i < mapPaths.Length; i++) {
            try {
                var mapPath = mapPaths[i];
                var mapString = File.ReadAllText(mapPath);
                var map = JsonUtility.FromJson<Map>(mapString);
                if (map.info.name != Path.GetFileNameWithoutExtension(mapPath)) {
                    throw new Exception("Map name does not match file name");
                }
                maps.Add(map);

                if (map.CheckMappingVersionUpdate()) {
                    SaveMap(map);
                }

            } catch (Exception e) {
                Debug.LogException(e);
            }
            yield return null;
        }


        yield return null;
        if (File.Exists(dataPath + "/positions.txt")) {
            positions = JsonUtility.FromJson<MapPositionWrapper>(File.ReadAllText(dataPath + "/positions.txt")).positions;
        }
        yield return null;
        if (File.Exists(dataPath + "/paths.txt")) {
            paths = JsonUtility.FromJson<MapPathWrapper>(File.ReadAllText(dataPath + "/paths.txt")).paths;
        }
        yield return null;
        if (File.Exists(dataPath + "/areas.txt")) {
            areas = JsonUtility.FromJson<MapAreaWrapper>(File.ReadAllText(dataPath + "/areas.txt")).areas;
        }
        yield return null;
        if (File.Exists(dataPath + "/markers.txt")) {
            markers = JsonUtility.FromJson<MapMarkerWrapper>(File.ReadAllText(dataPath + "/markers.txt")).markers;
        }

        yield return null;
    }

    public Map GetMap(string id) {
        return maps.FirstOrDefault(val => val.info.id == id);
    }

    public List<MapInfo> GetMapInfos() {
        return maps.Select(val => val.info).ToList();
    }
    public void SaveMap(Map map) {
        var prevMap = maps.FirstOrDefault(val => val.info.id == map.info.id);
        if (prevMap != null) {
            maps.Remove(prevMap);
        }
        maps.Add(map);
        if (!Directory.Exists(dataPath + "/Maps/")) {
            Directory.CreateDirectory(dataPath + "/Maps/");
        }
     
        Debug.Log("Saving Map " + (dataPath + "/Maps/" + map.info.name + ".map"));

        File.WriteAllText(dataPath + "/Maps/" + map.info.name + ".map", JsonUtility.ToJson(map));
        File.WriteAllBytes(dataPath + "/Maps/" + map.info.name + ".png", System.Convert.FromBase64String(map.base64Map));
    }

    #region MapObjects
    public MapPosition GetPosition(string positionGuid) {

        try {
            lock (positions) {
                return  positions.FirstOrDefault(val => val.guid == positionGuid);
            }
        } catch (Exception e) {
            Debug.LogException(e);
            return null;
        }
    }

    public bool SavePosition(MapPosition position) {

        try {
            lock (positions) {
                int index = positions.FindIndex(val => val.guid == position.guid);
                if (index < 0) {
                    positions.Add(position);
                } else {
                    positions[index] = position;
                }
                File.WriteAllText(dataPath + "/positions.txt", JsonUtility.ToJson(new MapPositionWrapper() { positions = positions }));
            }
            return true;
        } catch (Exception e) {
            Debug.LogException(e);
            return true;
        }
    }

    public bool SaveMarker(MapMarker marker) {
        try {
            lock (markers) {
                int index = markers.FindIndex(val => val.guid == marker.guid);
                if (index < 0) {
                    markers.Add(marker);
                } else {
                    markers[index] = marker;
                }
                File.WriteAllText(dataPath + "/markers.txt", JsonUtility.ToJson(new MapMarkerWrapper() { markers = markers }));
            }
            return true;
        } catch (Exception e) {
            Debug.LogException(e);
            return true;
        }
    }

    public bool SavePath(MapPath path) {
        try {
            lock (paths) {
                int index = paths.FindIndex(val => val.guid == path.guid);
                if (index < 0) {
                    paths.Add(path);
                } else {
                    paths[index] = path;
                }
                File.WriteAllText(dataPath + "/paths.txt", JsonUtility.ToJson(new MapPathWrapper() { paths = paths }));
            }
            return true;
        } catch (Exception e) {
            Debug.LogException(e);
            return true;
        }
    }
    public bool SaveArea(MapArea area) {
        try {
            lock (areas) {
                int index = areas.FindIndex(val => val.id == area.id);
                if (index < 0) {
                    areas.Add(area);
                } else {
                    areas[index] = area;
                }
                File.WriteAllText(dataPath + "/areas.txt", JsonUtility.ToJson(new MapAreaWrapper() { areas = areas }));
            }
            return true;
        } catch (Exception e) {
            Debug.LogException(e);
            return true;
        }
    }


    public bool DeletePosition(string positionGuid) {
        try {
            lock (positions) {
                int index = positions.FindIndex(val => val.guid == positionGuid);
                if (index > -1) {
                    positions.RemoveAt(index);
                }
                File.WriteAllText(dataPath + "/positions.txt", JsonUtility.ToJson(new MapPositionWrapper() { positions = positions }));
            }
            return true;
        } catch (Exception e) {
            Debug.LogException(e);
            return false;
        }
    }

    public bool DeleteMarker(string markerGuid) {

        try {
            lock (positions) {
                int index = markers.FindIndex(val => val.guid == markerGuid);
                if (index > -1) {
                    markers.RemoveAt(index);
                }
                File.WriteAllText(dataPath + "/markers.txt", JsonUtility.ToJson(new MapMarkerWrapper() { markers = markers }));
            }
            return true;
        } catch (Exception e) {
            Debug.LogException(e);
            return false;
        }
    }
    public bool DeletePath(string pathGuid) {
        try {
            lock (paths) {
                int index = paths.FindIndex(val => val.guid == pathGuid);
                if (index > -1) {
                    paths.RemoveAt(index);
                }
                File.WriteAllText(dataPath + "/paths.txt", JsonUtility.ToJson(new MapPathWrapper() { paths = paths }));
            }
            return true;
        } catch (Exception e) {
            Debug.LogException(e);
            return false;
        }
    }
    public bool DeleteArea(string id) {
        try {
            lock (areas) {
                int index = areas.FindIndex(val => val.id == id);
                if (index >= 0) {
                    areas.RemoveAt(index);
                }
                File.WriteAllText(dataPath + "/areas.txt", JsonUtility.ToJson(new MapAreaWrapper() { areas = areas }));
            }
            return true;
        } catch (Exception e) {
            Debug.LogException(e);
            return false;
        }
    }
    #endregion
}
