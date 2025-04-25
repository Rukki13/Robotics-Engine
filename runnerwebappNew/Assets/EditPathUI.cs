using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.UIElements;

public class EditPathUI : MonoBehaviour
{
    public PathUI current;


    public PositionUI _p0;
    public PositionUI _p1;
    public TMPro.TMP_Dropdown dirDropdown;

    public TMPro.TMP_Text p0name;
    public TMPro.TMP_Text p1name;

    public UnityEngine.UI.Image p0BtnImg;
    public UnityEngine.UI.Image p1BtnImg;

    public bool _forward;
    private void OnEnable() {
        selectPathPosIndex = -1;
    }

    public int SetDirection {
         
        set { current.path.forward = (0 == value); }
    }

    public bool isNewPath;
    public void StartEditNewPath() {
        current = Instantiate(FindObjectOfType<MapEditor>().pathUIPrefab, FindObjectOfType<MapEditor>().mapView.origin);
        current.path = new MapPath();
        current.path.mapId = FindObjectOfType<MapEditor>().mapView.loadedMap.info.id;
        StartEditPath(current);
        isNewPath = true;
        autoselect = true;

        selectPathPosIndex = 0;
    }
    public void StartEditPath(PathUI editpath) {
        gameObject.SetActive(true);
        current = editpath;
        _p0 = editpath.p0;
        _p1 = editpath.p1;
        _forward = editpath.path.forward;
        isNewPath = false;
        dirDropdown.value = _forward ? 0 : 1;
        autoselect = false;
    }
    public bool autoselect = false;
    void Update()
    {
        if(_p0 == null) {
            p0name.text = "-";
        } else {
            p0name.text = _p0.position.name;
        }
        if (_p1 == null) {
            p1name.text = "-";
        } else {
            p1name.text = _p1.position.name;
        }

        if (selectPathPosIndex == 0) {
            p0BtnImg.color = Color.yellow;
        } else {
            p0BtnImg.color = Color.white;
        }

        if (selectPathPosIndex == 1) {
            p1BtnImg.color = Color.yellow;
        } else {
            p1BtnImg.color = Color.white;
        }
    }
    public int selectPathPosIndex = -1;
    public void SelectPosition(PositionUI pos) {
        if(selectPathPosIndex == 0) {
            current.p0 = pos;   
            _p0 = pos;   
            current.path.p0 = pos.position.guid;
        } else if(selectPathPosIndex == 1) {
            current.p1 = pos;   
            _p1 = pos;
            current.path.p1 = pos.position.guid;
        }
        if (autoselect) {
            if (selectPathPosIndex == 0) {
                selectPathPosIndex = 1;
            } else if(selectPathPosIndex == 1){
                selectPathPosIndex = -1;
                autoselect = false;
            }
        } else {
            selectPathPosIndex = -1;
        }
    }

    public void StartSelectPosition(int index) {
        selectPathPosIndex = index;
        autoselect = false;
    }

    public void Cancel() {
        current.p0 = _p0;
        current.p1 = _p1;
        current.path.forward = _forward;
        if (isNewPath) {
            Destroy(current.gameObject);
        }
        gameObject.SetActive(false);

    }

    public void Delete() {
        FindObjectOfType<MapEditor>(false).paths.Add(current);
        AgvClient.main.StartCoroutine(AgvClient.main.DeletePath(current.path, delegate (bool netSuc, bool success) {
            if (success) {
                Destroy(current.gameObject);
                gameObject.SetActive(false);
            } else {
                GeneralPopup.main.Show("Failed to delete path", "");
            }
        }));
        
    }

    public void Apply() {
        current.path.p0 = current.p0.position.guid;
        current.path.p1 = current.p1.position.guid;
        FindObjectOfType<MapEditor>(false).paths.Add(current);
        AgvClient.main.StartCoroutine(AgvClient.main.SavePath(current.path, delegate (bool netSuc, bool success) {
            if (success) {
                gameObject.SetActive(false);
            } else {
                GeneralPopup.main.Show("Failed to save path", "");
            }
        }));
    }
}
