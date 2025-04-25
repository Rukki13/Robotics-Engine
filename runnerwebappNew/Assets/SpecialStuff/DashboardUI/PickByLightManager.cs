using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Collections;
using System;
using Newtonsoft.Json.Linq;

namespace PickByLight {
    public class PickByLightManager : MonoBehaviour {

        public TMPro.TMP_Text currentStationText;
        public static PickByLightManager main;
        public List<ShelfBox> boxes = new List<ShelfBox>();

        public string currentStation;

        public Sprite lockedSprite;
        public Sprite AddSprite;
        public Sprite deliverySprite;
        public Sprite orderSprite;

        public List<string> stations;


        public MapPosition[] positions;

        void Awake() {
            main = this;
            StartCoroutine(UpdateVariables());
        }

        // Update is called once per frame
        void Update() {
            currentStationText.text = currentStation;
        }
            void LateUpdate() { 
            if (!FindObjectOfType<BoxActionPopup>(true).isActiveAndEnabled) {
                if (FindObjectOfType<BoxActionPopup>(true).box == null) {

                    for (int i = 0; i < boxes.Count; i++) {
                        var box = boxes[i];
                        if (box.state == ShelfBox.State.Delivery || box.state == ShelfBox.State.Request) {
                            if (box.state == ShelfBox.State.Delivery) {
                                FindObjectOfType<BoxActionPopup>(true).ShowEmpty(box);
                            } else if (box.state == ShelfBox.State.Request) {
                                FindObjectOfType<BoxActionPopup>(true).ShowFill(box);
                            }
                            break;
                        }
                    }
                }
            }
        }


        public void OnDone() {

            var nextBox = boxes.FirstOrDefault(val => val.orderProgress == ShelfBox.OrderProgress.Delivery);

            if(nextBox != null) {
                var mission = new Mission() {
                    name = "GoToStation", modules = new List<string>() { typeof(AgvModule).GetCustomAttribute<ModuleName>().name }, commiands = new List<MissionCommand> {
                        //new SetVariableCommand("currentStation", ""),
                        new AgvModule.MoveToPositionCommand() { positionGuid = positions.First(val =>  val.name == nextBox.targetStation).guid },
                        new SetVariableCommand("currentStation", nextBox.targetStation),
                    }
                };

                AgvClient.main.StartCoroutine(AgvClient.main.AddCustomOrder(mission, null));
            } else {
                nextBox = boxes.FirstOrDefault(val => val.orderProgress == ShelfBox.OrderProgress.Pickup);

                if (nextBox != null) {
                    var mission = new Mission() {
                        name = "GoToStation", modules = new List<string>() { typeof(AgvModule).GetCustomAttribute<ModuleName>().name }, commiands = new List<MissionCommand> {
                        //new SetVariableCommand("currentStation", ""),
                        new AgvModule.MoveToPositionCommand() { positionGuid = positions.First(val =>  val.name == nextBox.requestStation).guid },
                        new SetVariableCommand("currentStation", nextBox.requestStation),
                        }
                    };
                    AgvClient.main.StartCoroutine(AgvClient.main.AddCustomOrder(mission, null));

                } else {
                    //Standby

                }
            }
        }

        IEnumerator UpdateVariables() {
            
            while (true) {
                yield return new WaitForSecondsRealtime(0.1f);

                yield return AgvClient.main.GetVariables(delegate (bool success, List<Variable> variables) {
                    try {
                        currentStation = variables.First(val => val.name == "currentStation").value;
                    }catch(Exception e) {
                        Debug.LogException(e);
                    }
                });
                positions = AgvClient.main.mapPositions.Where(val => val.name.StartsWith("Station")).ToArray();
                stations = positions.Select(val => val.name).ToList();
                RealtimeControllUIManager.main.AddCommand(new LEDStripRealtimeControll(boxes.Select(val => (Color32)val.color).ToList()) { id ="pickbylightLedStrip"});

            }

        }

    }
}