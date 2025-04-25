using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
[ExecuteInEditMode]
public class GlobalStyle : MonoBehaviour
{
    public static GlobalStyle _instance;
    public static GlobalStyle main { get {
            if (_instance == null) {
                _instance = FindObjectOfType<GlobalStyle>();    
            }
            return _instance;
        } }

    public List<Style> styles;

    public bool applyRealtime;
    private void Update() {
#if UNITY_EDITOR
        if (applyRealtime) {
            foreach (var item in FindObjectsOfType<StyledElement>())
            {
                item.OnEnable();
            }
        }
        
#endif
    }
}
[Serializable]
public class Style {
    public string name;
    public bool setImageColor;
    public Color imageColor;
    public bool setTextColor;
    public Color textColor;
    public bool setTextSize;
    public float textSize;
}