using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using System.Linq;
using System.Reflection;

namespace Knorr {
    public class EditOrderPositionPopup : MonoBehaviour {

        public KnorrSettings.OrderPosition original;
        public InputField nameInput;
        public Dropdown vlMarkerDropdown;
        public InputField liftInput;
        public InputField offsetInput;

        public Button currentHeightButton;
        public Button testOffsetButton;


        public Button applyButton;

        void Update() {
            applyButton.interactable = vlMarkerDropdown.value != -1 && !string.IsNullOrWhiteSpace(nameInput.text);
        }

        public void Apply() {
            original.name = nameInput.text;
            if (vlMarkerDropdown.value != -1 && vlMarkerDropdown.value < KnorrManager.main.markers.Count) {
                original.vlMarkerGuid = KnorrManager.main.markers[vlMarkerDropdown.value].guid;
            }

            original.lifterHeight = int.Parse(liftInput.text) / 1000.0f;
            original.lifterOffset = int.Parse(offsetInput.text) / 1000.0f;

            Hide();
        }

        public void SetCurrentHeight() {
            liftInput.text = (KnorrManager.main.realtimeInfo.lifterPosition * 1000).ToString("F0");
        }

        public void TestCurrentOffset() {
            float lifterHeight = int.Parse(liftInput.text) / 1000.0f;
            float lifterOffset = int.Parse(offsetInput.text) / 1000.0f;
            
            //TrulifterSaveDataManager.main.XMLRPCClient.LiftGotoPosition(lifterHeight + lifterOffset);
            var mission = new Mission() { name = "TestOffset", modules = new List<string>() { typeof(LifterModule).GetCustomAttribute<ModuleName>().name }, commiands = new List<MissionCommand> {
                 new LifterModule.SetLifterHeightCommand() { height = lifterHeight },
                new LifterModule.SetLifterHeightCommand() { height = lifterHeight - lifterOffset },
                new WaitCommand() { waittime = 1 },
                new LifterModule.SetLifterHeightCommand() { height = lifterHeight },

            } };
            string serialized = mission.Serialize();
            Debug.Log(serialized);
            StartCoroutine(FleetClient.main.HandleButtonRequest($"SaveMission?name={mission.name}&missionserialized={System.Web.HttpUtility.UrlEncode(serialized)}", delegate (bool success) {
                if (success) {
                    FleetClient.main.AddOrderToAGV("TestOffset", KnorrManager.main.agvInfo.id);
                } else {
                    GeneralPopup.main.Show($"Error", $"Failed to save mission '{mission.name}'");
                }

            }));
        }

        public void Cancel() {
            Hide();
        }

        public void Show(KnorrSettings.OrderPosition original, bool nameChangeable = true) {
            gameObject.SetActive(true);
            vlMarkerDropdown.ClearOptions();
            vlMarkerDropdown.AddOptions(KnorrManager.main.markers.Select(x => x.name).ToList());

            this.original = original;

            nameInput.text = original.name;
            nameInput.interactable = nameChangeable;
            vlMarkerDropdown.value = KnorrManager.main.markers.FindIndex(val => val.guid == original.vlMarkerGuid);
            liftInput.text = (original.lifterHeight * 1000).ToString();
            offsetInput.text = (original.lifterOffset * 1000).ToString();
        }

        public void Hide() {
            gameObject.SetActive(false);
        }
    }
}