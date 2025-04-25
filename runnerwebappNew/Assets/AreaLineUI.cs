using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AreaLineUI : MonoBehaviour
{
    public AreaPointUI p0;
    public AreaPointUI p1;
    public UnityEngine.UI.Image img;
    public void Initialize(AreaPointUI p0, AreaPointUI p1) {
        this.p0 = p0;
        this.p1 = p1;
    }

    private void Update() {
        transform.localPosition = (p0.transform.localPosition + p1.transform.localPosition) / 2;
        Vector3 dif = p0.transform.localPosition - p1.transform.localPosition;
        (transform as RectTransform).sizeDelta = new Vector3((transform as RectTransform).sizeDelta.x, dif.magnitude);
        (transform as RectTransform).localRotation = Quaternion.Euler(new Vector3(0, 0, Vector2.SignedAngle(Vector2.up, -dif)));
        transform.localScale = new Vector3((1 / transform.parent.lossyScale.x),1,1);
        img.pixelsPerUnitMultiplier = 9 / transform.localScale.x;
    }

    public void OnClick() {

        FindObjectOfType<EditAreaUI>().AddPoint(this, gameObject.GetComponentInParent<MapView>().origin.worldToLocalMatrix.MultiplyPoint(Input.mousePosition));
    }
}
