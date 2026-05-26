using System.Collections.Generic;
using TruOS.Shared;
using UnityEngine;


public class IOLightDriver : Driver, ILightDriver {
    [Configurable]
    public List<OutputPinAddress> pins = new List<OutputPinAddress>();
    public override void Initialize() {
        base.Initialize();
        OperationState = OperationState.Ready;
    }
    protected override void Update() {
        base.Update();



    }

    public void UpdateLight(int address, int offset, int count, Color[] colors) {
        pins[address].value = colors[0].grayscale > 0.5f;
    }
}
