using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

public class IoPinTruIo : IOPinInterface {
    public THE_TruIO truIo;

    public override bool ready { get => truIo.ready; protected set { } }

    protected override void Start() {
        base.Start();
        truIo.AddListener("rio", OnReceiveIn);
    }

    void OnReceiveIn(byte[] bytes) {
        pinsIn = Encoding.Default.GetString(bytes).Select(val => val == '1').ToArray(); // BytesToBoolArray(bytes);
    }
    protected override bool[] ReadPins() {
        truIo.Write("rio", new byte[] {0});
        return pinsIn;
    }

    protected override void SetPins(bool[] outPins) {
        if (truIo.ready) {
            truIo.Write("wio", string.Join("", outPins.Select(val => val ? "1" : "0")));
        }
    }

    public override IEnumerator SyncInputs() {
        yield return new WaitForSecondsRealtime(0.1f);
    }

    public override IEnumerator SyncOutputs() {
        yield return new WaitForSecondsRealtime(0.1f);
    }
}
