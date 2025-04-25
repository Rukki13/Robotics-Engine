using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PositionUI : MonoBehaviour
{
    public MapPosition position;
    public TMPro.TMP_Text label;

    public void Initialize(MapPosition position) {
        this.position = position;
        gameObject.transform.localPosition = new Vector3(position.x, position.y, 0);
        gameObject.transform.rotation = Quaternion.Euler(new Vector3(0, 0, position.r));
        label.text = position.name;
    }

    private void LateUpdate() {
        label.transform.rotation = Quaternion.Euler(0, 0, 0);
    }

    public void OnClick() {

        if(FindObjectOfType<EditPathUI>(false) && FindObjectOfType<EditPathUI>(false).selectPathPosIndex != -1) {
            FindObjectOfType<EditPathUI>(false).SelectPosition(this);
        } else {
            if (FindObjectOfType<EditPositionUI>(true).currentPosition == null) {
                FindObjectOfType<EditPositionUI>(true).StartMovePosition(this);
            }
        }
        
    }
}
