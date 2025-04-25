using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class StatusLedStripTruIo : StatusLedStrip {
    public THE_TruIO truIoClient;
    public string ledCmd = "led";

    
    protected override void SetLeds() {
        UpdateColors();
        truIoClient.Write(ledCmd, colors.Reverse().Select(val => ((Color32)val)).Select(val => (byte)((val.r & 0b11100000) + ((val.g & 0b11100000) >> 3) + ((val.b & 0b11100000) >> 6))).ToArray());
    }
}
