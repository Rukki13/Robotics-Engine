using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace Knorr {


    public class StationListElement : MonoBehaviour {
        public KnorrSettings.OrderPosition reference;
        public Text nameText;
        public Button editButton;

        private void Update() {
            if (nameText.text != reference.name) {
                nameText.text = reference.name;
            }
        }
    }
}