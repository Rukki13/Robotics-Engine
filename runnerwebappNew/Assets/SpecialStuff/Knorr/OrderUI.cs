using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace Knorr {

    public class OrderUI : MonoBehaviour {
        public string originName;
        public string targetName;
        public int priority;
        public MissionOrder order;
        public RectTransform orderUIElement;
        public Text originNameUIElement;
        public Text targetNameUIElement;
        public Text priorityNameUIElement;

        public State state = State.Initialisiert;
        public enum State {
            Initialisiert,
            Vorbereitung,
            Aufsammeln,
            Ablegen,
            Fertig,
            Fehlgeschlagen
        }

        public bool done;
        public bool pausing;
        public void Initialize(MissionOrder order) {
            this.order = order;
            this.priority = order.priority;

            if (order.missionName.Contains(">")) {
                originNameUIElement.text = order.missionName.Split('>')[0];
                targetNameUIElement.text = order.missionName.Split('>')[1];
            } else {
                originNameUIElement.text = "-";
                targetNameUIElement.text = order.missionName;
            }

           
            priorityNameUIElement.text = new string[] { "Niedrig", "Normal", "Hoch" }[priority];
            state = State.Initialisiert;
        }

        public string verboseStatus {
            get {
                string verboseStatus;
                if (pausing) {
                    verboseStatus = "Pausiert";
                } else {
                    verboseStatus = state.ToString();
                }
                return verboseStatus;
            }
        }

        private System.Diagnostics.Stopwatch timeSinceLastCommand = new System.Diagnostics.Stopwatch();

       //public void UpdateOrder() {
       //    if (pausing) {
       //        return;
       //    }
       //    switch (state) {
       //        case State.Vorbereitung:
       //            if (timeSinceLastCommand.ElapsedMilliseconds > 1000 && KnorrManager.main.realtimeInfo.state == AgvState.Ready ) {
       //                OrderManager.main.ExecutePickup(originPos);
       //                timeSinceLastCommand.Restart();
       //                state = State.Aufsammeln;
       //            }
       //            break;
       //        case State.Aufsammeln:
       //            if (timeSinceLastCommand.ElapsedMilliseconds > 1000 && KnorrManager.main.realtimeInfo.state == AgvState.Ready) {
       //                OrderManager.main.ExecutePutDown(targetPos);
       //                state = State.Ablegen;
       //            }
       //            break;
       //        case State.Ablegen:
       //            if (KnorrManager.main.realtimeInfo.state == AgvState.Ready) {
       //                state = State.Fertig;
       //                done = true;
       //            }
       //            break;
       //        case State.Fertig:
       //            break;
       //    }
       //}
       //
       //public void Play() {
       //    timeSinceLastCommand.Start();
       //
       //    if (pausing) {
       //        pausing = false;
       //        switch (state) {
       //            case State.Aufsammeln:
       //                state = State.Vorbereitung;
       //                break;
       //            case State.Ablegen:
       //                state = State.Aufsammeln;
       //                break;
       //        }
       //    } else {
       //        if (state == State.Initialisiert) {
       //            state = State.Vorbereitung;
       //        }
       //    }
       //}
        public void Pause() {
            pausing = true;
            //SaveManagerClient.main.saveDataManager.Stop();
        }

        public void Stop() {
            //SaveManagerClient.main.saveDataManager.Stop();
        }

        public void Cancel() {

            AgvClient.main.StartCoroutine(AgvClient.main.CancelOrder(order.guid, null));
            if (state != State.Initialisiert && !pausing) {
                Stop();
            }
            gameObject.SetActive(false);
        }

    }
}