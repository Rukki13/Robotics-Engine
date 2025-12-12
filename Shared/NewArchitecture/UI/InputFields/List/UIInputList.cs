using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class UIInputList : UIInput {



    public List<UIFieldConfiguration> children = new List<UIFieldConfiguration>();
    public RectTransform container;

    public List<UIInput> items;
    bool trimmed = false;
    public override object GetValue() {
        if (trimmed) {
            throw new Exception("list to long todo: backup fields");
        }
        return items.Select(val => val.GetValue()).ToList();
    }

    public override void SetValue(object value) {
        var listType = value.GetType().GenericTypeArguments[0];
        IList list = (IList)value;
        if (list.Count < items.Count) {
            items.GetRange(list.Count, items.Count - list.Count).ForEach(val => Destroy(val.gameObject));
            items.RemoveRange(list.Count, items.Count - list.Count);
        }
        int length = list.Count;
        trimmed = length > 100;
        length = Mathf.Min(length, 100);
        if (length > items.Count) {
            
            for (int i = items.Count; i < length; i++) {
                items.Add(UIInputs.main.InstantiateInput(listType, container, label));
                items[i].GetComponent<LayoutElement>().flow = LayoutElement.Flow.Break;
                items[i].GetComponent<LayoutElement>().margin.bottom = 5;

            }

        }

        for (int i = 0; i < length; i++) {
            items[i].SetValue(list[i]);

        }
        
        

    }

    
}

