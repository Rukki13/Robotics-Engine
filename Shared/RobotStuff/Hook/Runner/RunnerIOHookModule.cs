using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RunnerIOHookModule : HookModule {
#if ROBOT

    public OutPinAddress extendPin;
    public InPinAddress extendedPin;
    public override void SetHookNow(bool extend) {
        extendPin.value = extend;
    }
    public override bool GetHookNow() {
        return extendedPin.value;
    }

    public override IEnumerator SetHook(bool extend, Mission context = null) {
        extendPin.value = extend;
        //AgvInterface.main.SetLifter(extend);
        yield return new WaitForSecondsRealtime(12);
    }
    

#endif
}
