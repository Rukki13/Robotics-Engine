using System;
using TruOS.Shared;

public class IODevice : RobotDevice
{
    public IDIODriver ioDriver { get { return driver as IDIODriver; } }
    [Configurable]
    public int inputOffset;

    [Configurable]
    public bool[] dIn;

    [Configurable]
    public int outputOffset;
    [Configurable]
    public bool[] dOut;

    public override void Initialize()
    {
        base.Initialize();
        operationState = OperationState.Initializing;
    }

    protected override void Update()
    {
        base.Update();

        if (driver.operationState != OperationState.Ready) { return; }
        operationState = OperationState.Ready;
        for (int i = 0; i < dIn.Length; i++)
        {
            dIn[i] = ioDriver.inputs[i + inputOffset];
        }

        for (int i = 0; i < dOut.Length; i++)
        {
            ioDriver.outputs[i + outputOffset] = dOut[i];
        }
    }

    [ExportFunction("SetOutput")]
    public void SetOutput(int index, bool value)
    {
        dOut[index] = value;
        ioDriver.SetOutput(index + outputOffset, value);
    }
    [ExportFunction("GetOutput")]
    public bool GetOutput(int index) {
        return ioDriver.outputs[index];
    }

    [ExportFunction("GetInput")]
    public bool GetInput(int index)
    {
        return false;
    }

    [ExportFunction("GetInputWithOutVar")]
    public void GetInputWithOutVar(int index, [ExportParameter("Out Value", variableType = typeof(bool))] ProgramVariableReference var)
    {

    }

}
public enum IOPinActivation
{
    NormalyClosed,
    NormalyOpen,
}

[Serializable]
public class InputPinAddress
{
    [Configurable]
    public IODevice ioDevice;
    [Configurable]
    public int index;

    [Configurable]
    public bool invert;

    public bool value { get { return invert ? !ioDevice.dIn[index] : ioDevice.dIn[index]; } }
}

[Serializable]
public class OutputPinAddress
{
    [Configurable]
    public IODevice ioDevice;
    [Configurable]
    public int index;
    [Configurable]
    public bool invert;
    public bool value { get { return invert ? !ioDevice.dOut[index] : ioDevice.dOut[index]; } set { ioDevice.dOut[index] = invert ? !value : value; } }
}

public interface IDIODriver : IDriver
{
    public void SetOutput(int index, bool value);
    public bool[] inputs { get; }
    public bool[] outputs { get; }
}
