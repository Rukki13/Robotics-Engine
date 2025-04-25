using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;



public class StatusLedStripArduino : StatusLedStrip {
    public SerialPortTcpClient arduino;

    protected override void SetLeds() {
        UpdateColors();
        var val = (Color32)statusColor0;
        arduino.Send("led", colors.Reverse().Select(val => ((Color32)val)).Select(val => (byte)((val.r & 0b11100000) + ((val.g & 0b11100000) >> 3) + ((val.b & 0b11100000) >> 6))).ToArray());
    }
}
