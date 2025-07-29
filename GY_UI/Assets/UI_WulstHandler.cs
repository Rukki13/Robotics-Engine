using UnityEngine;
using TMPro;

public class UI_WulstHandler : MonoBehaviour
{
    private CanvasRenderer[] renderers;
    [SerializeField]
    private TMP_Text text_amount;
    [SerializeField]
    private int refillThreshold = 0;
    private float nextChange = 0.2f;
    private Color green = new Color(0.2156863f, 0.6431373f, 0.6117647f, 1f); //TruPhysics Green
    private Color red = new Color(0.6862745f, 0.2941177f, 0.3647059f, 1f); //TruPhysics Red


    void Start()
    {
        renderers = GetComponentsInChildren<CanvasRenderer>();
    }

    public void displayWulst(int amount)
    {
        for (int i = 0; i < renderers.Length; i++)
        {
            if (i != amount)
            {
                renderers[i].cull = true;
            }
            else
            {
                renderers[i].cull = false;
            }

            text_amount.text = amount.ToString();

            if (amount > refillThreshold)
            {
                text_amount.color = green;
            }
            else
            {
                text_amount.color = red;
            }
        }
    }

    void Update()
    {
        if (Time.time >= nextChange)
        {
            displayWulst((int)Time.time % 33);
            nextChange = Time.time + 1f;
        }
    }

}
