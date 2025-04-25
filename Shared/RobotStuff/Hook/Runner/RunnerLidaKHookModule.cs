using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RunnerLidaKHookModule : HookModule {
#if ROBOT
    public LidakController controller;
    public override void SetHookNow(bool extend) {
        controller.SetExtended(extend);
    }
    public override IEnumerator SetHook(bool extend, Mission context = null) {
        controller.SetExtended(extend);
        while (controller.status.extended != extend) {
            yield return new WaitForEndOfFrame();
        }
    }

    public override bool GetHookNow() {
        throw new System.NotImplementedException();
    }


#endif
}
