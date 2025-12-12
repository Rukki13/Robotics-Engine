using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class HierarchyUIItem : MonoBehaviour
{
    public Button expandToggle;
    public RectTransform expandedIcon;
    public GameObject content;
    public TMPro.TMP_Text name;
    public bool expanded = true;

    public RobotTransform item;
    public List<HierarchyUIItem> children = new List<HierarchyUIItem>();
    public Image selfImage;



    public void Initialize(RobotTransform item) {
        this.item = item;
        name.text = item.name;
    }


    public void UpdateHierarchy() {


        var currentChildren = item.children;

        if(currentChildren.Count > 0) {
            int s = 0;
        }

        //remove deleted
        for (int i = 0; i < children.Count; i++) {
            var child = children[i];
            if (!currentChildren.Contains(child.item)) {
                Destroy(child.gameObject);
                children.RemoveAt(i);
                i--;
            }
        }
        //add new
        for (int i = 0; i < currentChildren.Count; i++) {
            var childItem = currentChildren[i];
            bool found = false;
            for (int j = 0; j < children.Count; j++) {
                var child = children[j];
                if(child.item == childItem) {
                    found = true; 
                    break;
                }
            }

            if (!found) {
                var newChild = Instantiate(EnvironmentHierarchyUIRoot.main.prefab, content.transform);
                newChild.Initialize(childItem);
                children.Add(newChild);
            }
        }

        //Order
        children = children.OrderBy(val => currentChildren.IndexOf(val.item)).ToList();
        for (int i = 0; i < children.Count; i++) {
            children[i].transform.SetSiblingIndex(i);
        }


        for (int i = 0; i < children.Count; i++) {
            children[i].UpdateHierarchy();
        }

        expandToggle.gameObject.SetActive(children.Count > 0);

    }
    public void Update() {
        if(EnvironmentView.main.selectedRobotTransform == item) {
            selfImage.color = Color.lightGray;
        } else {
            selfImage.color = Color.clear;
        }
        if(item.name != name.text) {
            name.text = item.name;
        }


    }

    public void OnClickExpandToggle() {
        expanded = !expanded;
        content.SetActive(expanded);
        expandedIcon.transform.rotation = Quaternion.Euler(0, 0, expanded ? 0 : 90);

    }

    public void OnClick() {
        EnvironmentView.main.Select(item);
    }
}



