using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class AgvPreview : MonoBehaviour
{
    public AgvInfo info;
    public AgvRealtimeInfo realtimeInfo;

    public Image icon;
    public Image stationIcon;
    public RectTransform trailerPreview;
    public RectTransform footprint;
    public RectTransform agvRect;
    public RectTransform laserPoints;
    public RectTransform pathPoints;
    public TMPro.TMP_Text name;

    public void Initialize(AgvInfo agvInfo) {
        this.info = agvInfo;
        name.text = info.name;
    }

    public void SetFocus() {
        laserPoints.gameObject.SetActive(true);
        pathPoints.gameObject.SetActive(true);
    }
    public void SetBlur() {
        laserPoints.gameObject.SetActive(false);
        pathPoints.gameObject.SetActive(false);
    }
    private void LateUpdate() {
        name.transform.rotation = Quaternion.identity;
    }
    public void SetRealtimeInfo(AgvRealtimeInfo realtimeInfo) {
        this.realtimeInfo = realtimeInfo;
        if(DefaultHome.main.mapView.loadedMap == null || realtimeInfo.mapId != DefaultHome.main.mapView.loadedMap.info.id) {
            agvRect.gameObject.SetActive(false);
            return;
        } else {
            agvRect.gameObject.SetActive(true);
        }

        if (realtimeInfo == null || realtimeInfo.state == AgvState.Offline) {
            icon.color = new Color(0.5f, 0.5f, 0.5f, 0.5f);
            name.color = new Color(0.5f, 0.5f, 0.5f, 0.5f);
            stationIcon.enabled = false;
            footprint.sizeDelta = Vector2.zero;
        } else {
            Debug.Log(JsonUtility.ToJson(realtimeInfo));

            icon.color = Color.cyan;
            name.color = Color.cyan;
            stationIcon.enabled = realtimeInfo.hasStation;
            if (realtimeInfo.trailerAngle != -999) {
                trailerPreview.gameObject.SetActive(true);
                trailerPreview.localRotation = Quaternion.Euler(0,0,-realtimeInfo.trailerAngle);
            } else {
                trailerPreview.gameObject.SetActive(false);

            }
            footprint.sizeDelta = realtimeInfo.footprintRect.size;
            
            agvRect.localPosition = realtimeInfo.mapPosition;
            agvRect.rotation = Quaternion.Euler(new Vector3(0, 0, realtimeInfo.mapRotation));

            for (int i = 0; i < realtimeInfo.laserData.Count; i++) {
                if (i >= laserPoints.childCount) {
                    Instantiate(laserPoints.GetChild(0), laserPoints);
                }
                laserPoints.GetChild(i).gameObject.SetActive(true);
                var p = realtimeInfo.laserData[i]; ;
                laserPoints.GetChild(i).localPosition = float.IsNaN(p.x) || float.IsNaN(p.y) ? Vector2.zero : p;
            }

            for (int i = realtimeInfo.laserData.Count; i < laserPoints.childCount; i++) {
                laserPoints.GetChild(i).gameObject.SetActive(false);

            }

            for (int i = 0; i < realtimeInfo.navigationPath.Count; i++) {
                if (i >= pathPoints.childCount) {
                    Instantiate(pathPoints.GetChild(0), pathPoints);
                }
                pathPoints.GetChild(i).gameObject.SetActive(true);
                pathPoints.GetChild(i).localPosition = realtimeInfo.navigationPath[i];
            }
            
            for (int i = realtimeInfo.navigationPath.Count; i < pathPoints.childCount; i++) {
                pathPoints.GetChild(i).gameObject.SetActive(false);
            }
        }
    }


}
