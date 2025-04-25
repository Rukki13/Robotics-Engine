using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class UIConfigReferenceField : UIConfigField<string>
{
    public TMPro.TMP_Dropdown dropdown;

    public override string GetValue() {
        return dropdown.options[dropdown.value].text;
    }

    public override void OnInitialize() {
        
    }

    public override void SetValue(string value) {
        dropdown.value = dropdown.options.Select(val => val.text).ToList().IndexOf(value);
    }

    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
