using System.Collections;
using System.Collections.Generic;
using UnityEngine;
[ExecuteInEditMode]
public class BoxPreview : MonoBehaviour
{
    public BoxSize boxSize;
    public string destination;
    public TMPro.TMP_Text destinationUI;
    public enum BoxSize {
        Big,
        Small
    }
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {


        if(boxSize == BoxSize.Big) {
            GetComponent<RectTransform>().sizeDelta = new Vector2(GetComponent<RectTransform>().sizeDelta.y * 2, GetComponent<RectTransform>().sizeDelta.y);
        } else if(boxSize == BoxSize.Small) {
            GetComponent<RectTransform>().sizeDelta = new Vector2(GetComponent<RectTransform>().sizeDelta.y , GetComponent<RectTransform>().sizeDelta.y);
        }
        destinationUI.text = destination;



    }
}
