using System;
using System.Collections;
using UnityEngine;

public class IODevice : RobotDevice {
    public IIODriver ioDriver { get { return driver as IIODriver; } }

    public bool[] pinsIn;
    public bool[] pinsOut;

    [ExportFunction("SetOutput")]
    public IEnumerator SetOutput(int index, bool value) {
        yield return null;
    }
    
    [ExportFunction("GetInput", returnType = typeof(bool))]
    public IEnumerator GetInput(int index) {
        yield return null;
    }
    [ExportFunction("GetInputWithOutVar")]
    public IEnumerator GetInputWithOutVar(int index, [ExportParameter("Out Value", variableType = typeof(bool))] ProgramVariableReference var) {
        yield return null;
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