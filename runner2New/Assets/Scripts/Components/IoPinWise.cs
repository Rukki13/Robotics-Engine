
using System;
using System.Collections;
using System.Collections.Generic;
using TruMachineServerMessages;
using UnityEngine;

public class IoPinWise : IOPinInterface {
    public Wise wise;

    public override bool ready { get => true; protected set { } }

    protected override void Start() {
        base.Start();
        //truIo.AddListener("rio", OnReceiveIn);
    }

    void OnReceiveIn(byte[] bytes) {
        pinsIn = BytesToBoolArray(bytes);
    }
    protected override bool[] ReadPins() {
        //truIo.Send("rio", new byte[] { 0 });
        return pinsIn;
    }

    protected override void SetPins(bool[] outPins) {
       //if (truIo.ready) {
       //    truIo.Send("wio", BoolArrayToBytes(outPins));
       //}
    }

    public override IEnumerator SyncInputs() {
        yield return wise.GetDIStatus(delegate (bool[] inputs) { pinsIn = inputs; });
    }

    public override IEnumerator SyncOutputs() {
        yield return wise.SetDOStatus(pinsOut);
    }
}
