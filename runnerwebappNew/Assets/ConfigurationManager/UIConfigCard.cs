using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static ConfigurationUtillity;

public class UIConfigCard : MonoBehaviour
{
    public TMPro.TMP_Text title;
    public RectTransform content;
    public List<UIConfigField> fields = new List<UIConfigField>();

    public void Initialize(SerializedComponent component) {
        title.text = component.id;

        for (int i = 0; i < component.fields.Count; i++) {
            var field = Instantiate(TestConfigLoad.main.stringField, content);
            field.Initialize(component.fields[i]);
        }
    }
}
