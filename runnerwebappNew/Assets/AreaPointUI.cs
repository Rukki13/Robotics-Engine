using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AreaPointUI : MonoBehaviour
{
    public void Initialize(Vector2 point) {
        transform.localPosition = point;
    }
    private void LateUpdate() {
        transform.localScale = Vector3.one * (1 / transform.parent.lossyScale.x);

    }
    public void OnClick() {
        Select();
    }

    public void Select() {
        AreaPointUIHandle.main.Select(this);
    }
}
