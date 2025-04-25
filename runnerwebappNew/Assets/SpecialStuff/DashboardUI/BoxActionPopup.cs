using PickByLight;
using UnityEngine;

namespace PickByLight {
    public class BoxActionPopup : MonoBehaviour {
        public ShelfBox box;
        public bool isFill;

        public GameObject fillBoxPage;
        public GameObject emptyBoxPage;


        public TMPro.TMP_Text fillBoxPayloadText;
        public TMPro.TMP_Text emptyBoxPayloadText;

        public void ShowFill(ShelfBox box) {
            this.box = box;
            gameObject.SetActive(true);
            isFill = true;
            fillBoxPayloadText.text = box.payload;
            gameObject.SetActive(true);
            fillBoxPage.SetActive(true);
            emptyBoxPage.SetActive(false);
        }
        public void ShowEmpty(ShelfBox box) {
            this.box = box;
            gameObject.SetActive(true);
            isFill = false;
            emptyBoxPayloadText.text = box.payload;
            gameObject.SetActive(true);
            fillBoxPage.SetActive(false);
            emptyBoxPage.SetActive(true);
        }

        public void OnDone() {
            gameObject.SetActive(false);
            if (isFill) {
                box.filled = true;
            } else {
                box.filled = false;
                box.targetStation = "";
                box.requestStation = "";
            }
            this.box = null;
        }


    }
}