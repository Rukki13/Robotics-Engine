using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;
using System;
using System.Collections;
using System.Collections.Generic;

public class UIManager : MonoBehaviour
{
    public Transform ButtonGroup;
    public TMP_Text StatusText;
    public bool moving;
    int currentindex = -1;

    List<string> Buttonprogram;
    List<string> TruOSProgramName;

    void Start()
    {
        //toggleGroup = ButtonGroup.GetComponent<ToggleGroup>();
        for (int i = 0; i < ButtonGroup.childCount; i++)
        {
            int index = i;
            Button btn = ButtonGroup.GetChild(i).GetComponent<Button>();
            btn.onClick.RemoveAllListeners();
        }
    }

    IEnumerator Demo(int index, bool isOn)
    {
        while(moving)
        {
            yield return new WaitForSeconds(1f);
        }
        string dir = isOn ? "into" : "out";
        StatusText.text = $"moving {dir}  index {index}";
        currentindex = index;
        moving = true;
        yield return new WaitForSeconds(3f);

        moving = false;
        StatusText.text = "Free";
    }

    

#if UNITY_EDITOR
    [MenuItem("Tools/Update Name Text In Edit Mode")]
    private static void LoadUIDataInEditMode()
    {
        var buttonParent = GameObject.Find("Buttons").transform;

        for (int i = 0; i < buttonParent.childCount; i++)
        {
            buttonParent.GetChild(i).GetComponentInChildren<TMP_Text>().text = "Etage " + i.ToString();
        }
    }
#endif
}
