using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ProgramDetailView : MonoBehaviour
{

    
    public TMPro.TMP_InputField nameInput;
    public RectTransform content;
    public TMPro.TMP_Text tooltip;
    public UIProgramBlock currentBlock;
    public RectTransform currentDetails;
    public void Show(UIProgramBlock block) {
        
        Hide();
        if(currentDetails != null) {
            Destroy(currentDetails.gameObject);
        }
       
        currentBlock = block;
        currentDetails = block.deltailHolder;
        currentDetails.parent = content;
        currentDetails.gameObject.SetActive(true);
        
        nameInput.text = currentBlock.title.text;
        tooltip.text = block.tooltip;

        gameObject.SetActive(true);
        ProgramEditor.main.selectedBlock = block;

    }

    public void ChangeTitle(string newtitle) {
        if(currentBlock != null) {
            currentBlock.title.text = newtitle;
        }
    }
    public void Hide() {

        if (currentBlock != null) {
            currentDetails.gameObject.SetActive(false);
            
          

            currentDetails.parent = currentBlock.transform;
            currentBlock = null;
            currentDetails = null;
        }
        gameObject.SetActive(false);
        ProgramEditor.main.selectedBlock = null;
        nameInput.text = "";
        tooltip.text = "";
    }
}
