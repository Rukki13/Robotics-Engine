using TruOS.Shared;
using UnityEngine;

public class OpcuaDevice : RobotDevice
{
    public IOpcuaDriver opcuaDriver { get { return driver as IOpcuaDriver; } }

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

    [ExportFunction("WriteNodeInt")]
    public void WriteNodeInt(string node, int value)
    {
        Debug.Log($"Write OPCUA {node} .. {value}");
        opcuaDriver.WriteNodeInt(node, value);
    }

    [ExportFunction("WriteNodeString")]
    public void WriteNodeString(string node, string value)
    {
        Debug.Log($"Write OPCUA {node} .. {value}");
        opcuaDriver.WriteNodeString(node, value);
    }

    [ExportFunction("WriteNodeBool")]
    public void WriteNodeBool(string node, bool value)
    {
        Debug.Log($"Write OPCUA {node} .. {value}");
        opcuaDriver.WriteNodeBool(node, value);
    }

    [ExportFunction("ReadNodeInt")]
    public int ReadNodeInt(string node, [ExportParameter("Out Value", variableType = typeof(int))] ProgramVariableReference var)
    {
        int result = opcuaDriver.ReadNode<int>(node);
        Debug.Log($"Read OPCUA: {result}");
        var.SetValue(result);
        return result;
    }

    [ExportFunction("ReadNodeShort")]
    public int ReadNodeShort(string node, [ExportParameter("Out Value", variableType = typeof(short))] ProgramVariableReference var)
    {
        short result = opcuaDriver.ReadNode<short>(node);
        Debug.Log($"Read OPCUA: {result}");
        var.SetValue(result);
        return result;
    }

    [ExportFunction("ReadNodeString")]
    public void ReadNodeString(string node, [ExportParameter("Out Value", variableType = typeof(string))] ProgramVariableReference var)
    {
        string result = opcuaDriver.ReadNode<string>(node);
        Debug.Log($"Read OPCUA: {result}");
        var.SetValue(result);
    }

    [ExportFunction("ReadNodeBool")]
    public void ReadNodeBool(string node, [ExportParameter("Out Value", variableType = typeof(bool))] ProgramVariableReference var)
    {
        bool result = opcuaDriver.ReadNode<bool>(node);
        Debug.Log($"Read OPCUA: {result}");
        var.SetValue(result);
    }
}

public interface IOpcuaDriver : IDriver
{
    void WriteNodeInt(string node, int value);
    void WriteNodeString(string node, string value);
    void WriteNodeBool(string node, bool value);
    T ReadNode<T>(string node);
}

