using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

public class CanBusMiCan : CanBusInterface {
    public SerialPortClient serialPort;
    Thread initThread;
    bool initialized = false;
    public override bool ready { get { return serialPort.connected && initialized; } }

    private void Awake() {
        serialPort.Connect();

        initThread = new Thread(delegate() {
            serialPort.WriteLine($"init {(ushort)baudrate}");
            Thread.Sleep(100);
            serialPort.WriteLine($"init {(ushort)baudrate}");
            Thread.Sleep(100);
        initialized = true; }) ;
        initThread.Start();
    }

    protected override void Start() {
        base.Start();
    }


    protected override void Update() {
        base.Update();
    }

    protected override void OnApplicationQuit() {
        base.OnApplicationQuit();
        try { serialPort.Disconnect(); } catch { }
        try { initThread?.Abort(); } catch { }
    }

    protected override bool TryReceive(out CanMessage message) {
        while (true) {
            while (!serialPort.connected) {
                Thread.Sleep(1000);
            }
            var answer = serialPort.ReadLine();
            answer = answer.Replace("\r", "");
            answer = answer.Replace("\n", "");
            //answer = answer.Replace("\n", "");
            var split = answer.Split(' ');
            if (split.Length > 0 && split[0] == "MSG") {
                try {
                    uint cobId = Convert.ToUInt32(split[1], 16);
                    int length = Convert.ToInt32(split[2], 10);
                    byte[] data = new byte[length];
                    for (int d = 0; d < length; d++) {
                        data[d] = Convert.ToByte(split[d + 3], 16);
                    }

                    message = new CanMessage((ushort)cobId, data, answer);
                    return true;

                } catch (Exception e) {
                    Debug.LogError($"Problem while parsing CAN msg \"{answer}\"");
                    Debug.LogException(e);
                }
            }
            message = null;
            return false;
        }
    }

    protected override void Send(CanSdoRequest request) {
        var message = $"w m {request.canId} {request.bytes.Length} {string.Join(" ", request.bytes)}";
        //Debug.Log(message);
        lock (this) {
            serialPort.WriteLine(message);
        }
    }


}
