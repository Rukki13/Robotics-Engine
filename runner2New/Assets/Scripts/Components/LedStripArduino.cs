using System.Linq;
using System.Threading;
using UnityEngine;

public class LedStripArduino : LedStripInterface {
    public SerialPortClient serialPortClient;
    protected override void SetLeds() {
        for (int i = 0; i < colors.Length; i++) {
            Color32 col = colors[i];
            serialPortClient.WriteLine(i + " " + col.r + " " + col.g + " " + col.b);
            Thread.Sleep(100);
        }
    }
    //protected override void SetLeds() {
    //    string cmd = string.Join("\n", colors.Select((col, i) => i + " " + ((Color32)col).r + " " + ((Color32)col).g + " " + ((Color32)col).b));
    //    Debug.Log("LED: " + cmd);
    //    serialPortClient.WriteLine(cmd);
    //
    //}


}
