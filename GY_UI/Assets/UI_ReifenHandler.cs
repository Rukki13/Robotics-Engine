using UnityEngine;
using TMPro;

public class UI_ReifenHandler : MonoBehaviour
{
    [SerializeField]
    private TMP_Text id_text;
    public bool isOn;
    private CanvasRenderer renderer;
    private Color green = new Color(0f, 0.62f, 0.45f, 1f);
    private Color red = new Color(0.84f, 0.37f, 0f, 1f);

    void Start()
    {
        renderer = GetComponent<CanvasRenderer>();
    }

    public void Toggle()
    {
        if (isOn)
        {
            isOn = false;
            renderer.cull = true;
            id_text.color = red;
        }
        else
        {
            isOn = true;
            renderer.cull = false;
            id_text.color = green;
        }
    }

}
