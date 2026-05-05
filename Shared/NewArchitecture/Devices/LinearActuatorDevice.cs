using System;
using System.Threading;
using RosSharp.RosBridgeClient.Protocols;
using TruOS.Shared;
using UnityEngine;

public class LinearActuatorDevice : RobotDevice
{
    [Configurable] public string serialPort;
    [Configurable] public int deviceId;
    [Configurable] public string pythonPath = "py";
    private MightyZAPClient _mighty;
    [Configurable]
    public float openPos = 90;
    [Configurable]
    public float closedPos = 40;


    public override void Initialize()
    {
        base.Initialize();

        if (ownership == Ownership.Local)
        {
            _mighty = new MightyZAPClient(pythonPath, serialPort, deviceId);
        }
    }

    protected override void Update()
    {
        base.Update();
    }


    [ExportFunction("Open")]
    public void Open()
    {
        _mighty.Goto(openPos, 100, 800).Wait();
    }


    [ExportFunction("Close")]
    public void Close()
    {
        _mighty.Goto(closedPos, 100,800).Wait();
    }
}
