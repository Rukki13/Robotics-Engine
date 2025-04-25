using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

public class PickingSelectionInteractionPopup : InteractionPopup
{
    public Texture2D pickingImage;
    public RawImage rawImage;
    public bool setpos;
    public bool setRot;
    public RectTransform indicator;
    public Vector4 pickingUV;
    public void OnEnable() {

        rawImage.enabled = false;
        StartCoroutine(GetPickingImage());
        setpos = true;
        setRot = false;
        indicator.rotation = Quaternion.identity;
    }

    private void Update() {
        if (setpos) {
            indicator.position = Input.mousePosition;
        }
        if (setRot) {
            indicator.rotation = Quaternion.Euler(0,0, 180 + Vector2.SignedAngle(new Vector2(Input.mousePosition.x / Screen.width - pickingUV.x, (1 - Input.mousePosition.y / Screen.height) - pickingUV.y).normalized, Vector2.up));
        }
    }

    public IEnumerator GetPickingImage() {
        using (UnityWebRequest webRequest = UnityWebRequest.Get("http://" + agv.info.ip + $"/GetPickingImage")) {

            yield return webRequest.SendWebRequest();


            switch (webRequest.result) {
                case UnityWebRequest.Result.ConnectionError:
                case UnityWebRequest.Result.DataProcessingError:
                case UnityWebRequest.Result.ProtocolError:
                    GeneralPopup.main.Show("Failed to get image", "");
                    break;
                case UnityWebRequest.Result.Success:
                    pickingImage = new Texture2D(1, 1);
                    pickingImage.LoadImage(System.Convert.FromBase64String(JsonUtility.FromJson<HttpResponse<string>>(webRequest.downloadHandler.text).result));
                    rawImage.texture = pickingImage;
                    rawImage.enabled = true;
                    break;
            }
        }
    }

    public void OnImageClick() {
        if(setpos) {
            pickingUV.x = Input.mousePosition.x / Screen.width;
            pickingUV.y = 1 - Input.mousePosition.y / Screen.height;
            setpos = false;
            setRot = true;
        } else if(setRot){
            Vector2 dir = new Vector2(Input.mousePosition.x / Screen.width - pickingUV.x, (1-Input.mousePosition.y / Screen.height) - pickingUV.y).normalized;

            pickingUV.z = dir.x;
            pickingUV.w = dir.y;
            UnityWebRequest.Get("http://" + agv.info.ip + $"/SetPickingUV?x={pickingUV.x}&y={pickingUV.y}&z={pickingUV.z}&w={pickingUV.w}").SendWebRequest();
            gameObject.SetActive(false);
        }
    }
}
