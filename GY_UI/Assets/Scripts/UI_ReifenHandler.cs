using UnityEngine;
using TMPro;

public class UI_ReifenHandler : MonoBehaviour
{
    [SerializeField]
    private TMP_Text id_text;
    public bool isOn;
    private CanvasRenderer renderer;
    private Color green = new Color(0.2156863f, 0.6431373f, 0.6117647f, 1f); //TruPhysics Green
    private Color red = new Color(0.6862745f, 0.2941177f, 0.3647059f, 1f); //TruPhysics Red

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
