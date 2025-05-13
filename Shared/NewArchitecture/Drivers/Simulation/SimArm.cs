using System.Linq;
using System.Collections.Generic;
using UnityEngine;

public class SimArm : Driver, IArmDriver {

    [Configurable]
    public ArmDevice arm;

    [Configurable]
    public string ikSolverId;
    public IKProject5.JointController ikSolver;
    public override void Initialize() {
        base.Initialize();
        ikSolver = FindObjectsOfType<IKProject5.JointController>().FirstOrDefault(val => val.gameObject.name == ikSolverId);
    }
  
    void Update() {
        if (ownership == Ownership.Local) {
            for (int i = 0; i < 6; i++) {
                arm.jointAngles[i] = ikSolver.angle[i];

            }
            arm.tcpPosition = new Transformation(ikSolver.pos, ikSolver.rot);
        }
    }


    public void JointMove(JointAngles jointAngles) {
        ikSolver.linearMove = false;
        for (int i = 0; i < 6; i++) {
            ikSolver.angle[i] = jointAngles[i];
        }
    }

    public void LinearMove(Transformation target) {
        ikSolver.linearMove = true;
        ikSolver.pos = target.position;
        ikSolver.rot = target.rotation;
    }
}
