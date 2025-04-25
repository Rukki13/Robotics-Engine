using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class KpiManager : MonoBehaviour
{
    string path;
    public int interval = 10;
    // Start is called before the first frame update
    void Start()
    {
        path = Path.Join(Application.persistentDataPath, "KPI_" + System.DateTime.Now.ToString("yyyy-dd-M--HH-mm-ss") + ".csv");
        Debug.Log(path);
        
        File.WriteAllText(path, "sep=,\n");
        File.AppendAllText(path, string.Join(",", new string[] { "Time", "Avg Velocity", "Charge", "Count Measurements", "Status" }) + "\n");
        StartCoroutine(KpiCycle());
    }

 
    IEnumerator KpiCycle() {
        
        while (true) {
            float distance = 0;
            var begin = System.DateTime.Now;
            Vector2 lastPos = Navigation.NavigationAgent.main.state.position;
            float avgVel = 0;
            int i = 0;
            while(interval > (System.DateTime.Now - begin).TotalSeconds) {
                yield return new WaitForEndOfFrame();
                var currentPos = Navigation.NavigationAgent.main.state.position;
                avgVel += Mathf.Abs(AgvInterface.main.differentialDrive.linearCurrent);
                distance += (currentPos - lastPos).magnitude;
                lastPos = currentPos;
                i++;
            }
            avgVel = i > 0 ? (avgVel / i) : 0;
            string kpiLine = string.Join(", ", new string[] { System.DateTime.Now.ToString(), avgVel +"mps", AgvInterface.main.battery.batteryPercentage + "%", i.ToString(), StartTruOS.main.truOSInformation.aGVMode.ToString() }) + "\n";
            File.AppendAllText(path, kpiLine);
        }
    }

}
