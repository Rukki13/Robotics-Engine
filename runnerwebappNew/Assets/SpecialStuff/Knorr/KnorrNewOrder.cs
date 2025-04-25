using Knorr;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class KnorrNewOrder : MonoBehaviour
{

    public static KnorrNewOrder main;
    public Button addNewOrderButton;
    public Text originName;
    public Text targetName;
    public TMP_Dropdown priorityDropdown;
    private void Awake() {
        main = this;
    }
    public void SetOrderOrigin(string name) {
        originName.text = name;
    }
    public void SetOrderTarget(string name) {
        targetName.text = name;
    }
    private void Update() {
        addNewOrderButton.interactable = originName.text != "-" && targetName.text != "-";

    }
    public void AddNewOrder() {


        var origin = KnorrManager.main.settings.originStations.FirstOrDefault(val => val.name == originName.text);
        var target = KnorrManager.main.settings.targetStations.FirstOrDefault(val => val.name == targetName.text);

        var mission = new Mission() { name = originName.text + ">" + targetName.text,
            modules = new List<string>() {
                typeof(KnorrModule).GetCustomAttribute<ModuleName>().name,
                typeof(LifterModule).GetCustomAttribute<ModuleName>().name,
                typeof(ConveyorModule).GetCustomAttribute<ModuleName>().name,
                typeof(AgvModule).GetCustomAttribute<ModuleName>().name },
            commiands = new List<MissionCommand> {
                new SetVariableCommand() { variableName = "Status", value = "Aufnehmen " + origin.name },
                new KnorrModule.DockLifterCommand() { markerGuid = origin.vlMarkerGuid, lifterHeight = origin.lifterHeight },
                //new LifterModule.SetLifterHeightCommand() { height = origin.lifterHeight },
                //new AgvModule.DockingCommand() { markerGuid = origin.vlMarkerGuid },
                new ConveyorModule.BarrierDownCommand() { },
                new LifterModule.SetLifterHeightCommand() { height = origin.lifterHeight - origin.lifterOffset },
                new ConveyorModule.LoadOnceCommand() { },
                new LifterModule.SetLifterHeightCommand() { height = origin.lifterHeight },
                new ConveyorModule.BarrierUpCommand() { },
                new SetVariableCommand() { variableName = "Status", value = "Abladen " + target.name },
                new KnorrModule.DockLifterCommand() { markerGuid = target.vlMarkerGuid, lifterHeight = target.lifterHeight },

                //new LifterModule.SetLifterHeightCommand() { height = target.lifterHeight },
                //new AgvModule.DockingCommand() { markerGuid = target.vlMarkerGuid },
                new ConveyorModule.BarrierDownCommand() { },
                new LifterModule.SetLifterHeightCommand() { height = target.lifterHeight - target.lifterOffset },
                new ConveyorModule.UnloadOnceCommand() { },
                new LifterModule.SetLifterHeightCommand() { height = target.lifterHeight },
                new ConveyorModule.BarrierUpCommand() { },
            }
        };
        string serialized = mission.Serialize();
        Debug.Log(serialized);
        FleetClient.main.AddOrderToAGVCustom(mission, priorityDropdown.value, KnorrManager.main.agvInfo.id);
        mission.name = "TestOrder";
        serialized = mission.Serialize();
        StartCoroutine(FleetClient.main.HandleButtonRequest($"SaveMission?name={mission.name}&missionserialized={System.Web.HttpUtility.UrlEncode(serialized)}", delegate (bool success) {
            //if (success) {
            //    FleetClient.main.AddOrderCustom(mission, priorityDropdown.value);
            //} else {
            //    GeneralPopup.main.Show($"Error", $"Failed to save mission '{mission.name}'");
            //}
        }));



        //int insertIndex = orderListUIElement.childCount;
        //for (int i = 0; i < orderListUIElement.childCount; i++) {
        //    if (priorityDropdown.value > orderListUIElement.GetChild(i).GetComponent<OrderUI>().priority) {
        //        insertIndex = i;
        //        break;
        //    }
        //}

        //var order = Instantiate<OrderUI>(orderPrefab, orderListUIElement.transform);
        //var originPos = settings.originStations.First(val => val.name == originName.text);
        //var targetPos = settings.targetStations.First(val => val.name == targetName.text);
        //order.Initialize(originName.text, targetName.text, originPos, targetPos, priorityDropdown.value);
        //order.transform.SetSiblingIndex(insertIndex);
        originName.text = "-";
        targetName.text = "-";
        priorityDropdown.value = 1;
    }
    public StationListElement stationUIPrefab;
    public RectTransform originStationsContainer;
    public RectTransform stationsContainer;

    public void UpdateStationsList() {
        for (int i = stationsContainer.childCount - 1; i >= 0; i--) {
            Destroy(stationsContainer.GetChild(i).gameObject);
        }
        for (int i = originStationsContainer.childCount - 1; i >= 0; i--) {
            Destroy(originStationsContainer.GetChild(i).gameObject);
        }
        for (int i = 0; i < KnorrManager.main.settings.originStations.Count; i++) {
            var currentStation = KnorrManager.main.settings.originStations[i];
            var uiElement = Instantiate<StationListElement>(stationUIPrefab, originStationsContainer);
            uiElement.reference = currentStation;
            var b = uiElement.GetComponent<Button>();
            b.onClick.AddListener(delegate () { SetOrderOrigin(currentStation.name); });
        }

        for (int i = 0; i < KnorrManager.main.settings.targetStations.Count; i++) {
            var currentStation = KnorrManager.main.settings.targetStations[i];
            var uiElement = Instantiate<StationListElement>(stationUIPrefab, stationsContainer);
            uiElement.reference = currentStation;
            var b = uiElement.GetComponent<Button>();
            b.onClick.AddListener(delegate () { SetOrderTarget(currentStation.name); });
        }
    }

}
