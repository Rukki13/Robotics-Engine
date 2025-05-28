using System;
using System.Collections;
using UnityEngine;

public class IODevice : RobotDevice {
    public IDIODriver ioDriver { get { return driver as IDIODriver; } }

    public bool[] dIn;
    public bool[] dOut;

    [ExportFunction("SetOutput")]
    public void SetOutput(int index, bool value) {
        ioDriver.SetOutput(index, value);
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
    public bool value { get { return ioDevice.dIn[index]; } }
}
[Serializable]
public class OutputPinAddress {
    [Configurable]
    public IODevice ioDevice;
    [Configurable]
    public int index;
    public bool value { get { return ioDevice.dOut[index]; } set { ioDevice.dOut[index] = value; } }
}

public interface IDIODriver : IDriver {
    public void SetOutput(int index, bool value);


}
