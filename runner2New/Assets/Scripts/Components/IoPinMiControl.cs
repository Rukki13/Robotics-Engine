using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class IoPinMiControl : IOPinInterface {
    public MiControl miControl;


    private void Update() {
         
    }
    protected override bool[] ReadPins() {
        return BytesToBoolArray(miControl.ReadInPins());
    }
    byte safetyReset = 0;

    public override bool ready { get => miControl.canBus.ready; protected set => throw new System.NotImplementedException(); }
    public bool dirtyfuckingFix = true;
    protected override void SetPins(bool[] outPins) {
        safetyReset += 1;

        if (dirtyfuckingFix) {
            for (int i = 0; i < 4; i++) {
                outPins[i + 4] = (safetyReset & (1 << i)) > 0;
            }
        }
       
        miControl.SetOutPins(BoolArrayToBytes(outPins)[0]);
    }

    public override IEnumerator SyncInputs() {
       // throw new System.NotImplementedException();
        yield return null;
    }

    public override IEnumerator SyncOutputs() {
        yield return null;
        //throw new System.NotImplementedException();
    }
}
