using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using System.Linq;
namespace Knorr {

    public class SetupOrderPositionsPopup : MonoBehaviour {

        public StationListElement stationUIPrefab;
        public KnorrSettings settings;
        public EditOrderPositionPopup editOrderPositionPopup;
        public RectTransform originStationsContainer;
        public RectTransform targetStationsContainer;
        public StationListElement selectedStation;
        public Button removeStationButton;
        public TMPro.TMP_InputField chargingTimeoutInput;
        public TMPro.TMP_InputField chargingMinInput;
        public TMPro.TMP_InputField chargingMaxInput;


        public Dropdown chargingMissionDropdown;
        public void Show() {
            settings = JsonUtility.FromJson<KnorrSettings>(JsonUtility.ToJson(KnorrManager.main.settings));//Copy
            gameObject.SetActive(true);
            selectedStation = null;
            for (int i = originStationsContainer.childCount - 1; i >= 0; i--) {
                Destroy(originStationsContainer.GetChild(i).gameObject);
            }
            for (int i = targetStationsContainer.childCount - 1; i >= 0; i--) {
                Destroy(targetStationsContainer.GetChild(i).gameObject);
            }

            chargingTimeoutInput.text = settings.chargingTimeout.ToString();
            chargingMinInput.text = settings.chargingMin.ToString();
            chargingMaxInput.text = settings.chargingMax.ToString();

            for (int i = 0; i < settings.targetStations.Count; i++) {
                var currentStation = settings.targetStations[i];
                var uiElement = Instantiate<StationListElement>(stationUIPrefab, targetStationsContainer);
                uiElement.reference = currentStation;
                var b = uiElement.GetComponent<Button>();
                b.onClick.AddListener(delegate () { selectedStation = uiElement; });
                uiElement.editButton.gameObject.SetActive(true);
                uiElement.editButton.onClick.AddListener(delegate () {
                    editOrderPositionPopup.Show(uiElement.reference);
                });
            }
            for (int i = 0; i < settings.originStations.Count; i++) {
                var currentStation = settings.originStations[i];
                var uiElement = Instantiate<StationListElement>(stationUIPrefab, originStationsContainer);
                uiElement.reference = currentStation;
                var b = uiElement.GetComponent<Button>();
                b.onClick.AddListener(delegate () { selectedStation = uiElement; });
                uiElement.editButton.gameObject.SetActive(true);
                uiElement.editButton.onClick.AddListener(delegate () {
                    editOrderPositionPopup.Show(uiElement.reference);
                });
            }


            chargingMissionDropdown.ClearOptions();
            chargingMissionDropdown.AddOptions(KnorrManager.main.missionsList.Select(x => x.name).ToList());

            chargingMissionDropdown.value = KnorrManager.main.missionsList.FindIndex(val => val.name == "Charging");

        }
        private void Update() {
            removeStationButton.interactable = selectedStation != null;
        }

        public void EditShelfPosition(string name) {
            editOrderPositionPopup.Show(settings.originStations.First(val => val.name == name), false);
        }
        public void EditStationPosition(string name) {

        }

        public void AddStation(bool origin) {
            var i = 0;
            string newStationName = "New Station";

            var stationList = origin ? settings.originStations : settings.targetStations;
            while (stationList.Count(val => val.name == newStationName) > 0) {
                i++;
                newStationName = "New Station " + i;
            }
            var newStation = new KnorrSettings.OrderPosition(newStationName);

            stationList.Add(newStation);
            editOrderPositionPopup.Show(newStation);
            var uiElement = Instantiate<StationListElement>(stationUIPrefab, origin ? originStationsContainer : targetStationsContainer);
            uiElement.transform.SetSiblingIndex(0);
            uiElement.reference = newStation;
            var b = uiElement.GetComponent<Button>();
            b.onClick.AddListener(delegate () { selectedStation = uiElement; });
            uiElement.editButton.gameObject.SetActive(true);
            uiElement.editButton.onClick.AddListener(delegate () {
                editOrderPositionPopup.Show(uiElement.reference);
            });
        }

        public void RemoveStation(bool origin) {
            if (origin) {
                settings.originStations.Remove(selectedStation.reference);
            } else {
                settings.targetStations.Remove(selectedStation.reference);
            }
            Destroy(selectedStation.gameObject);

            selectedStation = null;
        }

        public void Hide() {
            gameObject.SetActive(false);
        }

        public void Save() {
            int.TryParse(chargingTimeoutInput.text, out settings.chargingTimeout);
            int.TryParse(chargingMinInput.text, out settings.chargingMin);
            int.TryParse(chargingMaxInput.text, out settings.chargingMax);

            //if (chargingMissionDropdown.value != -1 && chargingMissionDropdown.value < SaveManagerClient.main.listMissions.missions.Count) {
            //    settings.chargingMissionGuid = SaveManagerClient.main.listMissions.missions[chargingMissionDropdown.value].guid;
            //}
            KnorrManager.main.SaveSettings(settings);
            //OrderManager.Settings.Save(settings);

            Hide();
        }
    }
}