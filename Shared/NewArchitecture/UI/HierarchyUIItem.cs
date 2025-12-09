using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class HierarchyUIItem : MonoBehaviour
{
    public Button expandToggle;
    public RectTransform expandedIcon;
    public GameObject content;
    public TMPro.TMP_Text name;
    public bool expanded = true;

    public HierarchyUIItemWrapper item;
   public List<HierarchyUIItem> children = new List<HierarchyUIItem>();




    public void Initialize() {
        name.text = item.GetName();
    }


    public void Update() {

        var currentChildren = item.GetChildren();

        for (int i = 0; i < currentChildren.Count; i++) {

        }

        
    }

    public void OnClickExpandToggle() {
        expanded = !expanded;
        content.SetActive(expanded);
        expandedIcon.transform.rotation = Quaternion.Euler(0, 0, expanded ? 0 : 90);


    }
}
public  abstract class HierarchyUIItemWrapper {
    public abstract List<HierarchyUIItemWrapper> GetChildren();
    public abstract string GetName();
}
public abstract class HierarchyUIItemWrapper<T>  {
    public T item;
   
}



