using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using System.Linq;
using UnityEngine.Timeline;
using System.Reflection;
using Unity.IO.LowLevel.Unsafe;

public class EditPositionPopup : MonoBehaviour {
    public TMP_InputField posName;
    public TMP_InputField x;
    public TMP_InputField y;
    public TMP_InputField rotation;
    public PositionUI currentPosition;


    private void OnDisable() {
        currentPosition = null;
    }


    public void StartEdit(PositionUI position) {
        Debug.Log(position);
        currentPosition = position;
        gameObject.SetActive(true);
        posName.text = currentPosition.position.name;
        x.text = currentPosition.position.x.ToString();
        y.text = currentPosition.position.y.ToString();
        rotation.text = currentPosition.position.r.ToString();
    }

    public virtual void Save() {
        currentPosition.position.name = posName.text;
        currentPosition.position.x = float.Parse(x.text);
        currentPosition.position.y = float.Parse(y.text);
        currentPosition.position.r = float.Parse(rotation.text);
        switch (currentPosition) {
            case MarkerUI markerUI:
                AgvClient.main.StartCoroutine(AgvClient.main.SaveMarker(markerUI.marker, delegate (bool success, bool successSave) {
                    if (success) {
                        markerUI.Initialize(markerUI.marker);
                        gameObject.SetActive(false);
                    }
                }));
                break;
            case PositionUI positionUI:
                AgvClient.main.StartCoroutine(AgvClient.main.SavePosition(positionUI.position, delegate (bool success, bool successSave) {
                    if (success) {
                        positionUI.Initialize(positionUI.position);
                        gameObject.SetActive(false);
                    }
                }));
                break;
        }
       
    }
    public void Snap() {
        //var agvs = DefaultHome.main.robotRealtimeInfos.Where(val => val.state != AgvState.Offline && val.modules.Contains(typeof(AgvModule).GetCustomAttribute<ModuleName>().name) && val.mapId == currentPosition.position.mapId).ToArray();
        //float minDist = float.MaxValue;
        //AgvRealtimeInfo closest = null;
        //foreach (var agv in agvs) {
        //    Vector2 p = new Vector2();
        //    float.TryParse(x.text, out p.x);
        //    float.TryParse(y.text, out p.y);
        //    float dist = (agv.mapPosition - p).magnitude;
        //    if (dist < minDist) {
        //        minDist = dist;
        //        closest = agv; 
        //    }
        //}
        var closest = AgvClient.main.realtimeInfo;
        if( closest != null ) {
            SetSnap(closest);
        }
    }

    protected virtual void SetSnap(AgvRealtimeInfo toSnap) {
        x.text = toSnap.mapPosition.x.ToString();
        y.text = toSnap.mapPosition.y.ToString();
        rotation.text = toSnap.mapRotation.ToString();
    }
    public void Cancel() {
        gameObject.SetActive(false);
        currentPosition = null;
        posName.text = "";
        x.text = "";
        y.text = "";
        rotation.text = "";
    }
    public void Delete() {
       
        switch (currentPosition) {
            case MarkerUI markerUI:
                AgvClient.main.StartCoroutine( AgvClient.main.DeleteMarker(markerUI.marker, delegate (bool suc, bool success) {
                    if (success) {
                        gameObject.SetActive(false);

                        try {
                            if (MapMenu.main.isActiveAndEnabled) {
                                MapMenu.main.markers.Remove(MapMenu.main.markers.First(val => val.marker.guid == markerUI.marker.guid));
                                Destroy(markerUI.gameObject);
                            }
                        } catch (System.Exception e) {
                            Debug.LogException(e);
                        }
                        try { 
                            if (MapEditor.main.gameObject.activeSelf) {
                                MapEditor.main.markers.Remove(MapEditor.main.markers.First(val => val.marker.guid == markerUI.marker.guid));
                                Destroy(markerUI.gameObject);
                            } else if (AgvEditor.main.gameObject.activeSelf) {
                                AgvEditor.main.markers.Remove(AgvEditor.main.markers.First(val => val.marker.guid == markerUI.marker.guid));
                                Destroy(markerUI.gameObject);
                            }
                        } catch (System.Exception e) {
                            Debug.LogException(e);
                        }
                    }

                }));
                break;
            case PositionUI positionUI:
                AgvClient.main.StartCoroutine(AgvClient.main.DeletePosition(positionUI.position, delegate (bool succ, bool success) {
                    if (success) {
                        gameObject.SetActive(false);
                        try {
                            if (MapMenu.main.isActiveAndEnabled) {
                                MapMenu.main.positions.Remove(MapMenu.main.positions.First(val => val.position.guid == positionUI.position.guid));
                                Destroy(positionUI.gameObject);
                            }
                        } catch (System.Exception e) {
                            Debug.LogException(e);
                        }
                        try {
                            if (MapEditor.main.gameObject.activeSelf) {
                                MapEditor.main.positions.Remove(MapEditor.main.positions.First(val => val.position.guid == positionUI.position.guid));
                                Destroy(positionUI.gameObject);
                            } else if (AgvEditor.main.gameObject.activeSelf) {
                                AgvEditor.main.positions.Remove(AgvEditor.main.positions.First(val => val.position.guid == positionUI.position.guid));
                                Destroy(positionUI.gameObject);
                            }
                        }catch(System.Exception e) {
                               Debug.LogException(e);
                        }
                        
                    }
                }));
                break;
        }
    }




}
