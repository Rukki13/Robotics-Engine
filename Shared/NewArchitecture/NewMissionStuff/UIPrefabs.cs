using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
[ExecuteInEditMode]
public class UIPrefabs : MonoBehaviour
{

    public static UIPrefabs main;
    [SerializeField]
    private ContextMenu contextMenu;

    public TMPro.TMP_InputField intField;
    public TMPro.TMP_InputField floatField;
    public TMPro.TMP_InputField stringField;
    public EnumDropdown enumField;
    public RectTransform defaultEnvironmentObject;
    public Toggle boolField;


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
