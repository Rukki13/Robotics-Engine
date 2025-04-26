using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
[ExecuteInEditMode]
public class UIPrefabs : MonoBehaviour
{

    public static UIPrefabs main;

    [Header("Default")]
    public ContextMenu contextMenu;

    [Header("Configuration")]
    public UIComponentConfiguration componentConfigField;
    public UIFieldConfiguration configField;



    [Header("Old")]

    // Old remove asap >>>>>>>>>>>
    public TMPro.TMP_InputField intField;
    public TMPro.TMP_InputField floatField;
    public TMPro.TMP_InputField stringField;
    public EnumDropdown enumField;
    public RectTransform defaultEnvironmentObject;
    public Toggle boolField;
    // <<<<< Old remove asap


    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        main = this;
    }
}
