using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
public class AreaListitemUI : MonoBehaviour
{
    public Image colImage;
    public TMPro.TMP_Text typeName;
    public MapArea area;
    public void Initialize(MapArea area) {
        this.area = area;
        typeName.text = area.type.ToString();
        try {
            colImage.color = MapArea.colorCodes[area.type];
        } catch {
            colImage.color = Color.grey;
        }
    }

    public void OnClick() {
        //FindObjectOfType<EditAreaUI>(true).StartEdit(area);
    }
}
