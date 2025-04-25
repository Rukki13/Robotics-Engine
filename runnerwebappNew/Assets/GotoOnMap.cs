using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UIElements;

public class GotoOnMap : MonoBehaviour
{
    public RectTransform moveHandle;
    public RectTransform currentPosition;

    public EditPositionPopup editPositionPopup;
    public EditMarkerPopup editMarkerPopup;

    private void Start() {
        

    }
    private void Update() {
        moveHandle.transform.localScale = Vector3.one * (1 / moveHandle.parent.lossyScale.x);
        currentPosition.position = moveHandle.transform.position;
        currentPosition.rotation = moveHandle.transform.rotation;

        transform.rotation = Quaternion.identity;
    }
    private void LateUpdate() {
        transform.rotation = Quaternion.identity;

    }

    public void Show() {
        gameObject.SetActive(true);
        currentPosition.gameObject.SetActive(true);
        currentPosition.localPosition = DefaultHome.main.mapView.viewCenter;
        moveHandle.transform.position = currentPosition.position;
        moveHandle.transform.rotation = currentPosition.rotation;
        moveHandle.gameObject.SetActive(true);
        moveHandle.SetSiblingIndex(99999);

    }
    public void Apply() {
        var mission = new Mission() { name = "GoTo", modules = new List<string>() { typeof(AgvModule).GetCustomAttribute<ModuleName>().name }, commiands = new List<MissionCommand> { 
            new AgvModule.MoveToCustomCommand(currentPosition.localPosition, currentPosition.eulerAngles.z) } };
        AgvClient.main.StartCoroutine(AgvClient.main.AddCustomOrder(mission, null));
        gameObject.SetActive(false);
    }
   
    private void OnDisable() {
        currentPosition.gameObject.SetActive(false);
        gameObject.SetActive(false);
        moveHandle.gameObject.SetActive(false);
    }
}
