using UnityEngine;
using UnityEngine.UI;

public class UISelector : MonoBehaviour
{
    public Image[] selectedLines;
    public GameObject[] panels;
    public Toggle[] toggles;

    void Start()
    {
        for (int i = 0; i < toggles.Length; i++)
        {
            int index = i;
            toggles[i].onValueChanged.AddListener((isOn) => {
                if (isOn)
                    Activate(index);
            });
        }

        Activate(0);
    }

    void Activate(int activeIndex)
    {
        for (int i = 0; i < panels.Length; i++)
        {
            bool isActive = i == activeIndex;
            panels[i].SetActive(isActive);
            selectedLines[i].gameObject.SetActive(isActive);
        }
    }
}
