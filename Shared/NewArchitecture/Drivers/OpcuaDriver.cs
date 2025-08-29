using System;
using System.Threading;
using TruOpcuaNet21;
using TruOpcuaNet21.Authentication;
using UnityEngine;

public class OpcuaDriver : Driver, IOpcuaDriver
{
    public enum OpcuaAuthentication { Anonymous, Password, Ssl }

    [Configurable]
    public string opcuaEndPointUrl;

    [Configurable]
    public OpcuaAuthentication opcuaAuthentication;

    [Header("Password Auth")]
    [Configurable]
    public string opcuaUser;

    [Configurable]
    public string opcuaPassword;

    [Header("SSL Auth")]
    public SecurityPolicy opcuaSecurityPolicy;

    [Configurable]
    public string opcuaCertificatePath;

    [Configurable]
    public string opcuaKeyPath;

    [Configurable]
    public string opcuaKeyPassword;

    private OpcuaSession _opcua;

    private CancellationTokenSource _cancel = new();
    private CancellationToken _token;

    public override void Initialize()
    {
        base.Initialize();
        if (ownership == Ownership.Local)
        {
            _opcua = opcuaAuthentication switch
            {
                OpcuaAuthentication.Anonymous => new(opcuaEndPointUrl, AuthenticationSettingsFactory.GetAnonymousConnection()),
                OpcuaAuthentication.Password => new(opcuaEndPointUrl, AuthenticationSettingsFactory.GetPasswordConnection(opcuaUser, opcuaPassword)),
                OpcuaAuthentication.Ssl => new(opcuaEndPointUrl, AuthenticationSettingsFactory.GetSslConnection(opcuaSecurityPolicy, opcuaCertificatePath, opcuaKeyPath, opcuaKeyPassword)),
                _ => throw new Exception($"Unknown: {opcuaAuthentication}"),
            };

            _token = _cancel.Token;
            _opcua.StartSession();

            if (_opcua.FaultOccurred)
            {
                Debug.LogError("OPCUA Session not open.");
            }
            else
            {
                Debug.Log("OPCUA Session open.");
            }
        }
    }

    protected override void Update()
    {
        base.Update();
        if (ownership == Ownership.Local)
        {

        }
    }

    protected override void OnApplicationQuit()
    {
        base.OnApplicationQuit();
        if (ownership == Ownership.Local)
        {
            _cancel.Cancel();
            _opcua.CloseSession();
        }
    }

    T IOpcuaDriver.ReadNode<T>(string nodeId)
    {
        return _opcua.ReadNode<T>(nodeId, _token).Result;
    }

    void IOpcuaDriver.WriteNodeInt(string nodeId, int value)
    {
        Debug.Log($"Hello! {nodeId} ,, {typeof(int)} ,, {value}");
        _opcua.WriteNode(nodeId, value, _token);
    }

    void IOpcuaDriver.WriteNodeString(string nodeId, string value)
    {
        Debug.Log($"Hello! {nodeId} ,, {typeof(string)} ,, {value}");
        _opcua.WriteNode(nodeId, value, _token);
    }

    void IOpcuaDriver.WriteNodeBool(string nodeId, bool value)
    {
        Debug.Log($"Hello! {nodeId} ,, {typeof(bool)} ,, {value}");
        _opcua.WriteNode(nodeId, value, _token);
    }
}
