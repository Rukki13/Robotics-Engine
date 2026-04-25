using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[ExecuteInEditMode]
public class LayoutElementRoot : MonoBehaviour
{
    private RectTransform _parentT;
    private LayoutElement _layoutElement;

    void Start()
    {
        _parentT = transform.parent.GetComponent<RectTransform>();
        _layoutElement = GetComponent<LayoutElement>();
    }
    void LateUpdate() {
        if(_layoutElement == null) return;
        _layoutElement.CalcLayout(new LayoutElement.Offset(),_parentT.sizeDelta);
    }
}
