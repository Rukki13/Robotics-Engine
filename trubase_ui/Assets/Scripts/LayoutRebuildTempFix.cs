using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class LayoutRebuildTempFix : MonoBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        var layouts = GetComponentsInChildren<HorizontalOrVerticalLayoutGroup>();
        for (int i = 0; i < layouts.Length; i++) {
            LayoutRebuilder.MarkLayoutForRebuild(layouts[i].GetComponent<RectTransform>());

        }
    }
}
