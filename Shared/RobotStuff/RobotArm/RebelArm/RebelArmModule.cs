using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RebelArmModule : RobotArmModule {
#if ROBOT
    public CriControllerRebel controllerRebel;

    public override IEnumerator MoveJoints(List<float> jointPositions, Mission context = null) {
        throw new System.NotImplementedException();
    }

    public override IEnumerator PlayProgram(string programName, Mission context = null) {
        controllerRebel.RunProgramOnce(programName);
        yield return "We need to know if program is finished";
    }



#endif
}
