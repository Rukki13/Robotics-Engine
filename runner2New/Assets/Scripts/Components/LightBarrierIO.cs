using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LightBarrierIO : LightBarrier
{
    public override bool active { get { return inPin.value ? activationType == ActivationType.normalyClosed : activationType == ActivationType.normalyOpen; } }

    public InPinAddress inPin;
#if UNITY_EDITOR
    [SerializeField]
     bool _Active;
    private void Update() {
        _Active = active;

    }
#endif

}
