using System;
using System.Threading;
using RosSharp.RosBridgeClient.Protocols;
using UnityEngine;

public class LinearActuatorDevice : RobotDevice
{
    [Configurable] public string serialPort;
    [Configurable] public int deviceId;
    private MightyZAPClient _mighty;

    public override void Initialize()
    {
        base.Initialize();

        if (ownership == Ownership.Local)
        {
            _mighty = new MightyZAPClient("python", serialPort, deviceId);
        }
    }

    protected override void Update()
    {
        base.Update();


        // Device update code
    }


    [ExportFunction("Open")]
    public void Open()
    {
        _mighty.Open().Wait();
    }


    [ExportFunction("Close")]
    public void Close()
    {
        _mighty.Close().Wait();
    }
}
