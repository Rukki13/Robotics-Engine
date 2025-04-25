using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static AgvServer;
using UnityEngine.Networking;
using System.Linq;
using System;

public class StartupMission : MonoBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        StartCoroutine(StartupDelay());
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    IEnumerator StartupDelay() {

        yield return new WaitForSecondsRealtime(5);
        var startupMission = MissionManager.main.missions.FirstOrDefault(val => val.name == "OnStartup");

        Debug.Log("startup mission");
        if (startupMission != null) {
            MissionManager.main.AddOrder(startupMission, Guid.NewGuid().ToString());
        }
    }
}
