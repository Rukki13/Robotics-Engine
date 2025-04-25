using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using System.Linq;
using System.IO;
using System.Reflection;

namespace Knorr {


    public enum StationType {
        Origin,
        Target,
    }
    public class OrderManager : MonoBehaviour {
        [System.Serializable]
        public class AGVPosition {
            public Vector2 robotPose;
            public float orientation;
            public float lifterHeight;
            public string guid;
            public int posType;
            public bool takebox;
            public int[] indexlayers = new int[0];
            public float offsetReleaseShelf;
            public int stationID = 0;

            public float[] poseValueSideLoader = new float[3] { 0, 0, 0 };

            public AGVPosition() {
                robotPose = Vector2.zero;
                orientation = 0;
                guid = "";
                lifterHeight = 0f;
                posType = 0;
                takebox = true;
                offsetReleaseShelf = 0.05f;
            }
        }

        private static OrderManager _main;
        public static OrderManager main {
            get {
                if (_main == null) {
                    _main = FindObjectOfType<OrderManager>();
                }
                return _main;
            }
        }
        public bool play;
        public RectTransform currentOrderContainer;
        public OrderUI currentOrder;
        public Text currentOrderStatusText;
        [Header("General")]
        public KnorrSettings settings;
        public OrderUI orderPrefab;
        public SetupOrderPositionsPopup setupOrderPositionsPopup;
        public StationListElement stationUIPrefab;
        public RectTransform originStationsContainer;
        public RectTransform stationsContainer;
        [Header("New Order")]
        public Text originName;
        public Text targetName;
        public TMP_Dropdown priorityDropdown;
        public Button addNewOrderButton;
        [Header("Order Queue")]
        public RectTransform orderListUIElement;
        [Header("Order Mission")]
        public string programId;
        public string getBoxPoseId;
        public string putBoxPoseId;

        public AGVPosition getBoxPose;
        public AGVPosition putBoxPose;
        public AGVPosition chargingPose;

        // Start is called before the first frame update
        void Start() {

            //Debug.Log("REMOVE THIS! ONLY FOR DEBUGGING");
            //SaveManagerClient.main = FindObjectOfType<SaveManagerClient>(true);//
            //SaveManagerClient.main.VLMarkers = new MIRMainController.TruPositions();
            //SaveManagerClient.main.VLMarkers.positions = new List<MIRMainController.TruPositionData>();
            //SaveManagerClient.main.VLMarkers.positions.Add(new MIRMainController.TruPositionData() { name = "a", guid = System.Guid.NewGuid().ToString() });
            //SaveManagerClient.main.VLMarkers.positions.Add(new MIRMainController.TruPositionData() { name = "b", guid = System.Guid.NewGuid().ToString() });
            //SaveManagerClient.main.VLMarkers.positions.Add(new MIRMainController.TruPositionData() { name = "c", guid = System.Guid.NewGuid().ToString() });
            //SaveManagerClient.main.VLMarkers.positions.Add(new MIRMainController.TruPositionData() { name = "d", guid = System.Guid.NewGuid().ToString() });
            //SaveManagerClient.main.listMissions = new MIRMainController.ListResponseMissions();
            //SaveManagerClient.main.listMissions.missions = new List<MIRMainController.ResponseMissions>();
            //SaveManagerClient.main.listMissions.missions.Add(new MIRMainController.ResponseMissions() { name = "Charging Mission a", guid = System.Guid.NewGuid().ToString() });
            //SaveManagerClient.main.listMissions.missions.Add(new MIRMainController.ResponseMissions() { name = "Charging Mission b", guid = System.Guid.NewGuid().ToString() });
            //SaveManagerClient.main.listMissions.missions.Add(new MIRMainController.ResponseMissions() { name = "Charging Mission c", guid = System.Guid.NewGuid().ToString() });
            //SaveManagerClient.main.listMissions.missions.Add(new MIRMainController.ResponseMissions() { name = "Charging Mission s", guid = System.Guid.NewGuid().ToString() });
            //SaveManagerClient.main.listMissions.missions.Add(new MIRMainController.ResponseMissions() { name = "Charging Mission e", guid = System.Guid.NewGuid().ToString() });
        }

        //public void Play() {
        //    if (!play) {
        //        play = true;
        //        if (currentOrder != null) {
        //            currentOrder.Play();
        //        }
        //    }
        //}
        //public void Stop() {
        //    if (play) {
        //        play = false;
        //        currentOrder?.Pause();
        //    }
        //}

       


        bool loaded;
        bool charging;
        System.Diagnostics.Stopwatch chargingStopwatch = new System.Diagnostics.Stopwatch();
        // Update is called once per frame
        void Update() {
            if (!loaded) {
                try {
                    settings = KnorrSettings.Load();
                    UpdateStationsList();
                    loaded = true;
                } catch {
                    return;
                }
            }
            addNewOrderButton.interactable = originName.text != "-" && targetName.text != "-";

            //if (charging) {
            //    currentOrderStatusText.text = "Batterie aufladen";
            //} else {
            //    if (currentOrder != null) {
            //        currentOrderStatusText.text = currentOrder.verboseStatus;
            //    } else {
            //        currentOrderStatusText.text = "-";
            //    }
            //}

            //if (charging) {
            //    if (XMLRPCClientManager.main.truLifterInformation.battery_percentage < settings.chargingMax) {
            //        return;
            //    }
            //}
            //
            //if (XMLRPCClientManager.main.truLifterInformation.battery_percentage < settings.chargingMin) {
            //    charging = true;
            //    chargingPose.guid = settings.chargingMissionGuid;
            //    chargingPose.lifterHeight = 600;
            //    SaveManagerClient.main.LoadPosDirect(JsonUtility.ToJson(chargingPose));
            //    return;
            //}

            //if (play && (currentOrder == null || currentOrder.done)) {
            //    if (currentOrder != null) {
            //        Destroy(currentOrder.gameObject);
            //    }
            //    if (orderListUIElement.childCount > 0) {
            //        currentOrder = orderListUIElement.GetChild(0).GetComponent<OrderUI>();
            //        currentOrder.transform.parent = currentOrderContainer;
            //        if (play) {
            //            currentOrder.Play();
            //        }
            //    } else if (currentOrder != null) {
            //
            //    }
            //}
            //
            //if (play) {
            //    if (currentOrder != null) {
            //        currentOrder.UpdateOrder();
            //        chargingStopwatch.Reset();
            //        charging = false;
            //    } else {
            //        if (!charging && chargingStopwatch.Elapsed.TotalMinutes >= settings.chargingTimeout) {
            //            charging = true;
            //            chargingPose.guid = settings.chargingMissionGuid;
            //            chargingPose.lifterHeight = 600;
//          //              SaveManagerClient.main.LoadPosDirect(JsonUtility.ToJson(chargingPose));
            //        }
            //    }
            //}
        }

        public void SetOrderOrigin(string name) {
            originName.text = name;
        }
        public void SetOrderTarget(string name) {
            targetName.text = name;
        }

        public void UpdateStationsList() {
            for (int i = stationsContainer.childCount - 1; i >= 0; i--) {
                Destroy(stationsContainer.GetChild(i).gameObject);
            }
            for (int i = originStationsContainer.childCount - 1; i >= 0; i--) {
                Destroy(originStationsContainer.GetChild(i).gameObject);
            }
            for (int i = 0; i < settings.originStations.Count; i++) {
                var currentStation = settings.originStations[i];
                var uiElement = Instantiate<StationListElement>(stationUIPrefab, originStationsContainer);
                uiElement.reference = currentStation;
                var b = uiElement.GetComponent<Button>();
                b.onClick.AddListener(delegate () { SetOrderOrigin(currentStation.name); });
            }

            for (int i = 0; i < settings.targetStations.Count; i++) {
                var currentStation = settings.targetStations[i];
                var uiElement = Instantiate<StationListElement>(stationUIPrefab, stationsContainer);
                uiElement.reference = currentStation;
                var b = uiElement.GetComponent<Button>();
                b.onClick.AddListener(delegate () { SetOrderTarget(currentStation.name); });
            }
        }

        //public void AddNewOrder() {
        //    int insertIndex = orderListUIElement.childCount;
        //    for (int i = 0; i < orderListUIElement.childCount; i++) {
        //        if (priorityDropdown.value > orderListUIElement.GetChild(i).GetComponent<OrderUI>().priority) {
        //            insertIndex = i;
        //            break;
        //        }
        //    }
        //
        //    var order = Instantiate<OrderUI>(orderPrefab, orderListUIElement.transform);
        //    var originPos = settings.originStations.First(val => val.name == originName.text);
        //    var targetPos = settings.targetStations.First(val => val.name == targetName.text);
        //    order.Initialize(originName.text, targetName.text, originPos, targetPos, priorityDropdown.value);
        //    order.transform.SetSiblingIndex(insertIndex);
        //    originName.text = "-";
        //    targetName.text = "-";
        //    priorityDropdown.value = 1;
        //}


        //public void ExecutePickup(KnorrSettings.OrderPosition orderPos) {
        //    //getBoxPose.guid = orderPos.vlMarkerGuid;
        //    //getBoxPose.offsetReleaseShelf = orderPos.lifterOffset;
        //    //getBoxPose.lifterHeight = orderPos.lifterHeight;
        //    //SaveManagerClient.main.LoadPosDirect(JsonUtility.ToJson(getBoxPose));
        //    var mission = new Mission() { name = "TestPickup", modules = new List<string>() { typeof(LifterModule).GetCustomAttribute<ModuleName>().name }, commiands = new List<MissionCommand> { 
        //        new LifterModule.SetLifterHeightCommand() { height = orderPos.lifterHeight },
        //        new LifterModule.SetLifterHeightCommand() { height = orderPos.lifterHeight + orderPos.lifterOffset },
        //        new WaitCommand() { waittime = 1 },
        //        new LifterModule.SetLifterHeightCommand() { height = orderPos.lifterHeight },
        //    } };
        //    string serialized = mission.Serialize();
        //    Debug.Log(serialized);
        //    StartCoroutine(FleetClient.main.HandleButtonRequest($"SaveMission?name={mission.name}&missionserialized={System.Web.HttpUtility.UrlEncode(serialized)}", delegate (bool success) {
        //        if (success) {
        //            FleetClient.main.AddOrderToAGV("TestPickup", KnorrManager.main.agvInfo.id);
        //        } else {
        //            GeneralPopup.main.Show($"Error", $"Failed to save mission '{mission.name}'");
        //        }
        //
        //    }));
        //
        //}
        //public void ExecutePutDown(KnorrSettings.OrderPosition orderPos) {
        //    //putBoxPose.guid = orderPos.vlMarkerGuid;
        //    //putBoxPose.offsetReleaseShelf = orderPos.lifterOffset;
        //    //putBoxPose.lifterHeight = orderPos.lifterHeight;
        //    //SaveManagerClient.main.LoadPosDirect(JsonUtility.ToJson(putBoxPose));
        //
        //    var mission = new Mission() { name = "TestPlace", modules = new List<string>() { typeof(LifterModule).GetCustomAttribute<ModuleName>().name }, commiands = new List<MissionCommand> { new LifterModule.Unload() { height = orderPos.lifterHeight, offset = orderPos.lifterOffset } } };
        //    string serialized = mission.Serialize();
        //    Debug.Log(serialized);
        //    StartCoroutine(FleetClient.main.HandleButtonRequest($"SaveMission?name={mission.name}&missionserialized={System.Web.HttpUtility.UrlEncode(serialized)}", delegate (bool success) {
        //        if (success) {
        //            FleetClient.main.AddOrderToAGV("TestPlace", KnorrManager.main.agvInfo.id);
        //        } else {
        //            GeneralPopup.main.Show($"Error", $"Failed to save mission '{mission.name}'");
        //        }
        //
        //    }));
        //}


    }
}