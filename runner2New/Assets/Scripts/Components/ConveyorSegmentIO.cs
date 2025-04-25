using MathNet.Numerics;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ConveyorSegmentIO : ConveyorSegment {
    [Serializable]
    public class OutPinAddressState {
        public IOPinInterface iOPinInterface;
        public int index;
        public bool targetValue;
        public bool value { get { return iOPinInterface.pinsOut[index]; } set { iOPinInterface.pinsOut[index] = value; } }
    }
    public List<OutPinAddressState> forwardPins = new List<OutPinAddressState>();
    public List<OutPinAddressState> backwardPins = new List<OutPinAddressState>();
    public List<OutPinAddressState> stopPins = new List<OutPinAddressState>();
    private void Update() {
        SetState(state);
    }

    public void SetState(ConveyorState state) {
        this.state = state;
        switch (state) {
            case ConveyorState.Forward:
                for (int i = 0; i < forwardPins.Count; i++) {
                    forwardPins[i].value = forwardPins[i].targetValue;
                }
                break;
            case ConveyorState.Stop:
                for (int i = 0; i < stopPins.Count; i++) {
                    stopPins[i].value = stopPins[i].targetValue;
                }
                break;
            case ConveyorState.Backward:
                for (int i = 0; i < backwardPins.Count; i++) {
                    backwardPins[i].value = backwardPins[i].targetValue;
                }
                break;
            default:
                break;
        }
    }

}
