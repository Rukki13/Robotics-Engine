using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class ErrorPopupInstruction : MonoBehaviour
{
    public Button resetButton;
    public MissionEntry missionOrder;
    public TMPro.TMP_Text errorInfo;
    public TMPro.TMP_Text errorInstructionText;
    public RawImage errorInstructionImage;


    public RectTransform errorContainer;
    public TMPro.TMP_Text statusInfo;

    public List<ErrorResetInstruction> resetInstructions = new List<ErrorResetInstruction>();

    [System.Serializable]
    public class ErrorResetInstruction {
        public string errorName;
        public string errorInstructionText;
        public Texture2D errorInstructionImage;
    }


    public void PopUpdate(MissionEntry order) {
        this.missionOrder = order;
        
        if (order.status == MissionStatus.Error) {

            var instruction = resetInstructions.FirstOrDefault(val => val.errorName == order.errorInfo);
            if(instruction != null) {

                errorInfo.text = order.errorInfo +  "\n" + instruction.errorInstructionText;
                if (instruction.errorInstructionImage != null) {
                    errorInstructionImage.gameObject.SetActive(true);
                    errorInstructionImage.texture = instruction.errorInstructionImage;
                } else {
                    errorInstructionImage.gameObject.SetActive(false);
                }
            } else {
                errorInfo.text = order.errorInfo;
                errorInstructionImage.gameObject.SetActive(false);
            }

            gameObject.SetActive(true);

        } else {
            gameObject.SetActive(false);
        }


    }

    public void ResetError() {
        StartCoroutine(AgvClient.main.ResetMissionError(missionOrder.guid, null));
    }
}
