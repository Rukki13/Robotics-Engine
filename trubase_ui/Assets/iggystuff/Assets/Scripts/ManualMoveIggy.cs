using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class ManualMoveIggy : MonoBehaviour
{

    public UIJoystick runnerJoystick;
    public List<UISlider> jointSlidersRight;
    public List<UISlider> jointSlidersLeft;
    public UICartManual cartRight;
    public UICartManual cartLeft;

    public DifferentialDriveControler diffController;
    ArmDevice rightArm;
    ArmDevice leftArm;
    // Start is called before the first frame update
    void Start()
    {
        
    }
    Coroutine runnerCoroutine;
    Coroutine rightJOintJog;
    Coroutine leftJOintJog;
    // Update is called once per frame
    void Update()
    {
        if(diffController == null) {
            diffController = FindObjectOfType<DifferentialDriveControler>();
            return;
        }
        
        if (runnerJoystick.input != Vector2.zero) {
            if(runnerCoroutine == null) {
                runnerCoroutine = StartCoroutine(SendRunnerCommand());
            }
        } else {
            runnerCoroutine = null;
        }
        if (rightArm == null) {
            rightArm = FindObjectsOfType<ArmDevice>().FirstOrDefault(val => val.name.ToLower().Contains("right"));
            return;
        }
        if (leftArm == null) {
            leftArm = FindObjectsOfType<ArmDevice>().FirstOrDefault(val => val.name.ToLower().Contains("left"));
            return;
        }
        bool asdf = false;
        for (int i = 0; i < 6; i++) {
            if (jointSlidersRight[i].Value != 0) {
                asdf = true;
            }
        }
        if (asdf ) {
            if(rightJOintJog == null) {
                rightJOintJog = StartCoroutine(SendJointCommand(jointSlidersRight, rightArm));
            }
        } else {
            rightJOintJog = null;
        }

        asdf = false;
        for (int i = 0; i < 6; i++) {
            if (jointSlidersLeft[i].Value != 0) {
                asdf = true;
            }
        }
        if (asdf) {
            if (leftJOintJog == null) {
                leftJOintJog = StartCoroutine(SendJointCommand(jointSlidersLeft, leftArm));
            }
        } else {
            leftJOintJog = null;
        }
    }


    public IEnumerator SendRunnerCommand() {
        while (runnerJoystick.input != Vector2.zero) {

            yield return Cluster.main.RealtimeCommand(new RealtimeControllCommand<Vector2>(diffController.id, nameof(DifferentialDriveControler.manualMove), new Vector2(runnerJoystick.input.y, runnerJoystick.input.x)));
            yield return new WaitForSeconds(0.1f);
        }
        yield return Cluster.main.RealtimeCommand(new RealtimeControllCommand<Vector2>(diffController.id, nameof(DifferentialDriveControler.manualMove), Vector2.zero));
    }




    public IEnumerator SendJointCommand(List<UISlider> sliders, ArmDevice arm) {
        while (true) {
            bool asdf = false;
            JointAngles jointAngles = new JointAngles();
            for (int i = 0; i < 6; i++) {
                jointAngles[i] = sliders[i].Value * 30;
                if (sliders[i].Value != 0) {
                    asdf = true;
                }
            }
            if (asdf) {
                yield return Cluster.main.RealtimeCommand(new RealtimeControllCommand<JointAngles>(arm.id, nameof(ArmDevice.jointVelocities), jointAngles));

            } else {
                break;
            }
            yield return new WaitForSeconds(0.01f);
        }
        yield return Cluster.main.RealtimeCommand(new RealtimeControllCommand<JointAngles>(arm.id, nameof(ArmDevice.jointVelocities), new JointAngles()));
    }

}
