using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace Knorr {

    public class KnorrManager : MonoBehaviour {
        public static KnorrManager main;
        public List<MapMarker> markers;
        public List<MissionInstanceUI> missionsList;
        public AgvInfo agvInfo;
        public AgvRealtimeInfo realtimeInfo;
        public KnorrSettings settings;
        public MapView mapView;
        public string mapId;
        public RectTransform agvIcon;
        private void Awake() {
            main = this;
            // Debug.Log("asdf" + UnityEngine.WebGLInput.captureAllKeyboardInput);
#if UNITY_WEBGL
            WebGLInput.captureAllKeyboardInput = true;
#endif
        }

        void Start () {

            FleetClient.main.GetVariableAsync("KnorrSettings", delegate (Variable variable) {
                settings = JsonUtility.FromJson<KnorrSettings>(variable.value);
                KnorrNewOrder.main.UpdateStationsList();
            });
            FleetClient.main.GetMarkers("", delegate (List<MapMarker> mapMarkers) {
                markers = mapMarkers.Where(val => val.markerType == MapMarkerType.VL).ToList();
            });
            mapView.LoadMap(mapId, null);
            StartCoroutine(UpdateRealtimeInfo());
            StartCoroutine(UpdateQueue());

        }

        public void SaveSettings(KnorrSettings settings) {
            this.settings = settings;

            FleetClient.main.SetVariable("KnorrSettings", JsonUtility.ToJson(settings), delegate(bool success) {

            });
            KnorrNewOrder.main.UpdateStationsList();

        }


        IEnumerator UpdateRealtimeInfo() {
            while (true) {

                yield return FleetClient.main.GetAgvRealtimeInfoAsync(agvInfo.id, delegate (AgvRealtimeInfo info) {
                    realtimeInfo = info;
                    agvIcon.localPosition = realtimeInfo.mapPosition;
                    agvIcon.localRotation = Quaternion.Euler(0,0,realtimeInfo.mapRotation);

                });

                yield return new WaitForSecondsRealtime(1);
            }
        }
        public UnityEngine.UI.Text statusText;
        public RectTransform queueContainer;
        public OrderUI currentOrder;
        public OrderUI orderPrefab;
        IEnumerator UpdateQueue() {
            while (true) {
                bool done1 = false;
                bool done2 = false;
                System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
                FleetClient.main.GetOrderQueue(delegate (List<MissionOrder> orders) {
                    done1 = true;
                    for (int i = queueContainer.childCount-1; i >= 0; i--) {
                        Destroy(queueContainer.GetChild(i).gameObject);
                    }
                    var current = orders.FirstOrDefault(val => val.status == MissionStatus.Assigned || val.status == MissionStatus.Executing || val.status == MissionStatus.Error);
                    if(current != null) {
                        currentOrder.gameObject.SetActive(true);
                        currentOrder.Initialize(current);
                    } else {
                        currentOrder.gameObject.SetActive(false);
                    }
                    orders = orders.Where(val => val.status == MissionStatus.Queued || val.status == MissionStatus.Assigning).ToList();
                    
                    for (int i = 0; i < orders.Count; i++) {
                        Instantiate(orderPrefab, queueContainer).Initialize(orders[i]);
                    }

                });
                while (!done1 && sw.ElapsedMilliseconds < 10000) {
                    yield return new WaitForEndOfFrame();
                }
                if (!currentOrder.gameObject.activeSelf) {
                    done2 = true;

                    statusText.text = "-";
                } else {
                    StartCoroutine(FleetClient.main.GetVariable("Status", delegate (Variable variable) {
                        done2 = true;
                        Debug.Log("Status is: " + variable.value);
                        statusText.text = variable.value;
                    }));
                }
               

                while (!done2 && sw.ElapsedMilliseconds < 10000) {
                    yield return new WaitForEndOfFrame();
                }

                
                yield return new WaitForSecondsRealtime(1);
            }
        }


    }
}