using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using UnityEngine;



[Serializable]
public class LEDStripRealtimeInfo : ModuleRealtimeInfo {
    public List<string> values = new List<string>();
}
[Serializable]
public class LEDStripRealtimeControll : ModuleRealtimeControll {
    public List<string> values = new List<string>();

    public LEDStripRealtimeControll() {

    }

    public LEDStripRealtimeControll(List<Color32> colors) {
        values = colors.Select(val => ColorToHex(val)).ToList();
    }


    public static string ColorToHex(Color32 color) {
        return string.Format("#{0:X2}{1:X2}{2:X2}", color.r, color.g, color.b);
    }

    // Convert Hex String to Color32
    public static Color32 HexToColor(string hex) {
        if (hex.StartsWith("#"))
            hex = hex.Substring(1);

        if (hex.Length != 6) {
            Debug.LogError("Invalid hex length. Must be 6 characters.");
            return new Color32(255, 255, 255, 255); // Default to white
        }

        byte r = byte.Parse(hex.Substring(0, 2), System.Globalization.NumberStyles.HexNumber);
        byte g = byte.Parse(hex.Substring(2, 2), System.Globalization.NumberStyles.HexNumber);
        byte b = byte.Parse(hex.Substring(4, 2), System.Globalization.NumberStyles.HexNumber);

        return new Color32(r, g, b, 255);
    }
}

[ModuleName("LEDStrip", "#949494")]
public class LEDStripModule : Module<LEDStripRealtimeInfo, LEDStripRealtimeControll> {
#if ROBOT
    public static LEDStripModule main;
    public LedStripInterface ledStrip;

    private void Awake() {
        base.Awake();
        main = this;
    }
    private void Update() {
        //debugInPins = ledStrip.pinsIn.ToArray();
        //debugOutPins = ledStrip.pinsOut.ToArray();
        //realtimeInfo.inputs = ledStrip.pinsIn.ToArray();
        //realtimeInfo.outputs = ledStrip.pinsOut.ToArray();
    }

    public IEnumerator SetColor(int index, int count, Color32 color, Mission context) {
       
        if (index < 0 || index + count >= ledStrip.colors.Length) {
            yield break;
            //while (true) {
            //    yield return context.WaitForErrorResolve("Index out of range");
            //}
        }
        for (int i = index; i < count +index; i++) {
            ledStrip.colors[i] = color;
        }
    }

    public override void OnStop() {
        base.OnStop();
    }

    public override void ExecuteRealtimeCommand(DateTime sendTime, LEDStripRealtimeControll cmd) {
        for (int i = 0; i < cmd.values.Count && i < ledStrip.colors.Length; i++) {
            ledStrip.colors[i] = HexToColor(cmd.values[i]);
        }
    }

   

#endif
    public static string ColorToHex(Color32 color) {
        return string.Format("#{0:X2}{1:X2}{2:X2}", color.r, color.g, color.b);
    }

    // Convert Hex String to Color32
    public static Color32 HexToColor(string hex) {
        if (hex.StartsWith("#"))
            hex = hex.Substring(1);

        if (hex.Length != 6) {
            Debug.LogError("Invalid hex length. Must be 6 characters.");
            return new Color32(255, 255, 255, 255); // Default to white
        }

        byte r = byte.Parse(hex.Substring(0, 2), System.Globalization.NumberStyles.HexNumber);
        byte g = byte.Parse(hex.Substring(2, 2), System.Globalization.NumberStyles.HexNumber);
        byte b = byte.Parse(hex.Substring(4, 2), System.Globalization.NumberStyles.HexNumber);

        return new Color32(r, g, b, 255);
    }
    #region commands
    [CommandCathegory("LEDStrip")]
    [CommandName("Set Color")]
    public class SetColorCommand : MissionCommand {
        [BlockParameter("Index", BlockParameterType.Int)]
        [SerializeParameter(0)]
        public int index;
        [BlockParameter("Count", BlockParameterType.Int)]
        [SerializeParameter(0)]
        public int count;
        [BlockParameter("Color", BlockParameterType.Text)]
        [SerializeParameter(1)]
        public string color;
        public SetColorCommand() { }
        public SetColorCommand(int index, int count, Color32 color) { this.index = index; this.count = count; this.color = ColorToHex(color); }

#if ROBOT
        protected override IEnumerator ExecuteSelf(Mission context) {
            using (context.EnterStatusScope("SetIO")) {

                yield return LEDStripModule.main.SetColor(index, count, HexToColor( color), context);
            }
        }
#endif


    }

    #endregion
}
