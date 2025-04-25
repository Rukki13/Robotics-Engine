using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static PickByLight.ShelfBox;
namespace PickByLight {
    public class ShelfBox : MonoBehaviour {
        public TMPro.TMP_Text title;
        public TMPro.TMP_Text subtitle;
        public Button button;
        public Image icon;
        public GameObject blockedBox;
        public GameObject ledIndicator;
        public string payload;
        public string targetStation;
        public string requestStation;


        public GameObject AddPopup;
        public GameObject deliveryPopup;
        public GameObject requestPopup;
        public bool filled;

        public Color color;
        public State state;
        public enum State {
            Free,
            Locked,
            Delivery,
            Request
        }
        public OrderProgress orderProgress;
        public enum OrderProgress {
            None,
            Pickup,
            Delivery,
        }


        // Start is called once before the first execution of Update after the MonoBehaviour is created
        void Start() {

        }

        // Update is called once per frame
        void Update() {


            if (!string.IsNullOrWhiteSpace(requestStation) || !string.IsNullOrWhiteSpace(requestStation)) {
                if (filled) {
                    orderProgress = OrderProgress.Delivery;
                } else {
                    orderProgress = OrderProgress.Pickup;
                }
            } else {
                orderProgress = OrderProgress.None;
            }

            switch (orderProgress) {
                case OrderProgress.None:
                    state = State.Free;
                    break;
                case OrderProgress.Pickup:
                    if(PickByLightManager.main.currentStation == requestStation) {
                        state = State.Request;
                    } else { 
                        state = State.Locked;
                    }
                    break;
                case OrderProgress.Delivery:
                    if (PickByLightManager.main.currentStation == targetStation) {
                        state = State.Delivery;
                    } else {
                        state = State.Locked;
                    }
                    break;
                default:
                    break;
            }


            switch (state) {
                case State.Free:
                    color = Color.green;
                    icon.sprite = PickByLightManager.main.AddSprite;
                    blockedBox.GetComponent<MeshRenderer>().material.color = Color.clear;
                    break;
                case State.Locked:
                    color = Color.red;
                    icon.sprite = PickByLightManager.main.lockedSprite;
                    blockedBox.GetComponent<MeshRenderer>().material.color =  Color.black;
                    break;
                case State.Delivery:
                    color = Color.red;
                    icon.sprite = PickByLightManager.main.deliverySprite;
                    blockedBox.GetComponent<MeshRenderer>().material.color = new Color(0, 1, 1, 0.5f);
                    break;
                case State.Request:
                    color = Color.red;
                    icon.sprite = PickByLightManager.main.orderSprite;
                    blockedBox.GetComponent<MeshRenderer>().material.color = new Color(0, 1, 1, 0.5f);

                    break;
                default:
                    break;
            }

            if(state == State.Free) {
                title.text = "";
                subtitle.text = "";
            } else {
                title.text = requestStation + "\n" + targetStation;
                subtitle.text = payload;

            }

            if (FindObjectOfType<BoxActionPopup>(true).isActiveAndEnabled && FindObjectOfType<BoxActionPopup>(true).box == this) {
                color = Color.cyan;
                blockedBox.GetComponent<MeshRenderer>().material.color = ((int)(Time.timeSinceLevelLoad * 1.6f)) % 2 == 0 ? Color.clear : new Color(0, 1, 1, 0.5f); 
            }
            ledIndicator.GetComponent<MeshRenderer>().material.color = color;

        }

        public void OnClick() {
            switch (state) {
                case State.Free:
                    FindObjectOfType<AddPickByLightPopup>(true).Show(this);
                    break;
                case State.Locked:
                    icon.sprite = PickByLightManager.main.lockedSprite;
                    break;
                case State.Delivery:
                    icon.sprite = PickByLightManager.main.deliverySprite;
                   // FindObjectOfType<BoxActionPopup>(true).ShowEmpty(this);
                    break;
                case State.Request:
                    icon.sprite = PickByLightManager.main.orderSprite;
                    //FindObjectOfType<BoxActionPopup>(true).ShowFill(this);
                    break;
                default:
                    break;
            }
        }
    }
}