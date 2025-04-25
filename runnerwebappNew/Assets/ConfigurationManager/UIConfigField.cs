using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static ConfigurationUtillity;

public abstract class UIConfigField :MonoBehaviour {
    public TMPro.TMP_Text name;
    public SerializedField field;
    public void Initialize(SerializedField field) {
        this.field = field;
        this.name.text = field.name;

        OnInitialize();
       // Deserialize();
    }

    public abstract void OnInitialize();
    public abstract void Deserialize();

    }
public abstract class UIConfigField<T> : UIConfigField {
    

    public override void Deserialize() {
        SetValue((T)field.value);
    }


    public abstract void SetValue(T value);
    public abstract T GetValue();
}
