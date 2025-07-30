using UnityEngine;

public class UI_Toggler : MonoBehaviour
{
    [SerializeField]
    private UI_ReifenHandler [] reifen;
    private float nextToggle = 0.1f;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {
        if (Time.time >= nextToggle)
        {
            toggle((int)Time.time % 8);
            nextToggle = Time.time + 1;
        }
    }

    void toggle(int id)
    {
        reifen[id].Toggle();
    }
}
