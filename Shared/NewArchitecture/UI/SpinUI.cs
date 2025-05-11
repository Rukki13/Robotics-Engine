using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
public class SpinUI : MonoBehaviour
{
    public float speed;

    public Image spinIcon;

    public float progress;
    // Start is called before the first frame update
    void Start()
    {
        
    }
  
    // Update is called once per frame
    void Update()
    {
        //transform.rotation = Quaternion.Euler(0, 0, transform.rotation.eulerAngles.z + Time.deltaTime * speed);
        progress += Time.deltaTime * speed;
        progress = progress % 1;
        spinIcon.fillAmount =  1 -Mathf.Abs(progress * 2 - 1) * 0.9f;
        transform.rotation = Quaternion.Euler(0, 0, -Mathf.Clamp01(progress * 2 -1) * 360 + (-progress * 360));
    }


   
    public void Show() {
        progress = 0;
        Update();
        gameObject.SetActive(true);
    }
    public void Hide() {
        gameObject.SetActive(false);
    }
}
