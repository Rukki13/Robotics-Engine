using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SignalBar : MonoBehaviour
{
    public List<GameObject> signalBars = new List<GameObject>();
    public float currentSignal;

    // Update is called once per frame
    void Update()
    {
        for (int i = 0; i < signalBars.Count; i++) {
            signalBars[i].SetActive(false);
        }
        signalBars[Mathf.RoundToInt(Mathf.Clamp01(currentSignal) * (signalBars.Count - 1))].SetActive(true);
    }
}
