using System;
using System.Collections;
using UnityEngine;

public class IODevice : RobotDevice {
    public IIODriver ioDriver { get { return driver as IIODriver; } }

    public bool[] pinsIn;
    public bool[] pinsOut;

    [ExportFunction("SetOutput")]
    public void SetOutput(int index, bool value) {
    }
    
    [ExportFunction("GetInput")]
    public bool GetInput(int index) {
        return false;
    }
    [ExportFunction("GetInputWithOutVar")]
    public void GetInputWithOutVar(int index, [ExportParameter("Out Value", variableType = typeof(bool))] ProgramVariableReference var) {
      
    }

}
public enum IOPinActivation {
    NormalyClosed,
    NormalyOpen,
}
[Serializable]
public class InputPinAddress {
    [Configurable]
    public IODevice ioDevice;
    [Configurable]
    public int index;
    public bool value { get { return ioDevice.pinsIn[index]; } }
}
[Serializable]
public class OutputPinAddress {
    [Configurable]
    public IODevice ioDevice;
    [Configurable]
    public int index;
    public bool value { get { return ioDevice.pinsOut[index]; } set { ioDevice.pinsOut[index] = value; } }
}