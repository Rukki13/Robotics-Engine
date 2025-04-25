using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TimeLog : MonoBehaviour
{
    DateTime lastDateTime = DateTime.MinValue;

    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        DateTime currentDateTime = DateTime.Now;
        if (currentDateTime.TimeOfDay.Minutes != lastDateTime.TimeOfDay.Minutes) {
            lastDateTime = currentDateTime;
            Debug.Log("DebugTime: " + currentDateTime.ToString());
        }
    }
}
