using System.Collections;
using System.Collections.Generic;
using UnityEngine;
[ExecuteInEditMode]
public class LayoutElementRoot : MonoBehaviour
{
    // Update is called once per frame
    //void Update() {
    //    GetComponent<LayoutElement>().CalcLayout(new LayoutElement.Offset(),(transform.parent as RectTransform).sizeDelta);
    //
    //}
    void LateUpdate() {
        GetComponent<LayoutElement>().CalcLayout(new LayoutElement.Offset(),(transform.parent as RectTransform).sizeDelta);

    }
}
