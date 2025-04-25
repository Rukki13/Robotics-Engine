using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Profiling;

public class ProcessLogger : ILogable
{
    [LogParameter]
    public long memoryUsage;

    [LogParameter]
    public string diskSpace;
    private void Awake() {
        StartCoroutine(ProcessLog());
    }
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    
    IEnumerator ProcessLog() {


        while (true) {
            memoryUsage = GC.GetTotalMemory(false);
            diskSpace = "";
            DriveInfo[] allDrives = DriveInfo.GetDrives();
            foreach (DriveInfo d in allDrives) {
                if (d.IsReady) {
                    diskSpace += ($" {d.Name} {d.TotalFreeSpace}");
                }

            }
            
            yield return new WaitForSecondsRealtime(logInterval);

        }
    }
   
}
