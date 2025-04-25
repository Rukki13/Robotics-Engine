using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class CustomToggle : MonoBehaviour
{
    public GameObject enabledGraphic;
    public GameObject disabledGraphic;

    private bool _isOn;
    public bool isOn { get { return _isOn; } set { _isOn = value; UpdateGraphic(); } }

    public UnityEvent OnChange = new UnityEvent();

    // Start is called before the first frame update
    void Start()
    {
        UpdateGraphic();
    }


    public void UpdateGraphic() {
        if (_isOn) {
            enabledGraphic.SetActive(true);
            disabledGraphic.SetActive(false);
        } else {
            enabledGraphic.SetActive(false);
            disabledGraphic.SetActive(true);
        }
    }
    
    public void OnClick() {
        isOn = !isOn;
        OnChange.Invoke();
    }
    
}
