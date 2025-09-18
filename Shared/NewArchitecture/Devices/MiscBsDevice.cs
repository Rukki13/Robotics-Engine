using UnityEngine;

// We are coding in the fast lane today! Written for Ekoda, PLEASE delete it after that.
public class MiscBsDevice : RobotDevice
{
    public IMiscBsDriver miscBsDriver { get { return driver as IMiscBsDriver; } }

    public override void Initialize()
    {
        base.Initialize();
        operationState = OperationState.Initializing;

        // Device init code
    }

    protected override void Update()
    {
        base.Update();

        if (driver.operationState != OperationState.Ready) { return; }
        operationState = OperationState.Ready;

        // Device update code
    }

    [ExportFunction("GetAtlasCopcoData")]
    public string GetAtlasCopcoData([ExportParameter("Out Value", variableType = typeof(string))] ProgramVariableReference var)
    {
        Debug.Log($"Ask Atlas Copco for data");
        (float peakTorque, float torque, string torqueUnit) data = miscBsDriver.GetAtlasCopcoData();
        string result = $"Peak Torque: {data.peakTorque}{data.torqueUnit}; Torque: {data.torque}{data.torqueUnit}";
        Debug.Log($"Atlas Copco result: {result}");
        var.SetValue(result);
        return result;
    }

    [ExportFunction("RunZivid")]
    public void RunZivid()
    {
        Debug.Log($"Run Zivid");
        miscBsDriver.RunZividProgram();
    }
}

public interface IMiscBsDriver : IDriver
{
    (float peakTorque, float torque, string torqueUnit) GetAtlasCopcoData();
    void RunZividProgram();
}