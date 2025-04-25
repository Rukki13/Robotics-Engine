using System.Linq;
using UnityEngine;
using UnityEngine.UI;
namespace PickByLight {
    public class AddPickByLightPopup : MonoBehaviour {


        public TMPro.TMP_Dropdown sendStationDropdown;
        public TMPro.TMP_Dropdown receiveStationDropdown;
        public TMPro.TMP_InputField sendItemText;
        public TMPro.TMP_InputField receiveItemText;

        public GameObject decidePanel;
        public GameObject sendPanel;
        public GameObject receivePanel;
        public ShelfBox box;
        public void Show(ShelfBox box) {
            this.box = box;
            gameObject.SetActive(true);
        }

        // Start is called once before the first execution of Update after the MonoBehaviour is created
        void OnEnable() {
            decidePanel.SetActive(true);
            sendPanel.SetActive(false);
            receivePanel.SetActive(false);
            sendItemText.text = "";
            receiveItemText.text = "";
            sendStationDropdown.options.Clear();
            sendStationDropdown.options = PickByLightManager.main.stations.Select(val => new TMPro.TMP_Dropdown.OptionData(val)).ToList();
            sendStationDropdown.value = 0;
            receiveStationDropdown.options.Clear();
            receiveStationDropdown.options = PickByLightManager.main.stations.Select(val => new TMPro.TMP_Dropdown.OptionData(val)).ToList();
            receiveStationDropdown.value = 0;
        }


        public void AddSend() {
            gameObject.SetActive(false);
            box.payload = sendItemText.text;
            box.targetStation = PickByLightManager.main.stations[sendStationDropdown.value];
            box.requestStation = PickByLightManager.main.currentStation;
            //FindObjectOfType<BoxActionPopup>(true).ShowFill(box);
        }

        public void AddReceive() {
            gameObject.SetActive(false);
            box.payload = receiveItemText.text;
            box.targetStation = PickByLightManager.main.currentStation;
            box.requestStation = PickByLightManager.main.stations[receiveStationDropdown.value];
        }



    }
}