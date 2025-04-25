using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DropdownGeneral : MonoBehaviour
{
    public RectTransform container;

    // Start is called before the first frame update
    void Start()
    {
        
    }

    public void OnEnable() {
        container.gameObject.SetActive(false);
    }


    public Rect rect;
    // Update is called once per frame
    void Update()
    {
        if (container.gameObject.activeSelf) {

            Vector3[] corners = new Vector3[4];
            container.GetWorldCorners(corners);
            rect = new Rect(new Vector2(corners[0].x, Screen.height - corners[0].y), corners[2] - corners[0]);
            

            

            if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2)) {
               
                Debug.Log(rect + " " + Input.mousePosition);
                if (rect.Contains(Input.mousePosition)) {
                    
                } else {
                    container.gameObject.SetActive(false);
                }
            }
        }
    }



    public void Show() {
        container.gameObject.SetActive(true);
        
    }
    public void Hide() {
        container.gameObject.SetActive(false);
    }
}
