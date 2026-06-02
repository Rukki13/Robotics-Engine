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
                runnerCoroutine = StartCoroutine(SendRunnerCommand(runnerJoystick.input));
            }
        } else {
            runnerCoroutine = null;
        }
        if (rightArm == null) {
            rightArm = FindObjectsOfType<ArmDevice>().FirstOrDefault(val => val.Name.ToLower().Contains("right"));
            return;
        }
        if (leftArm == null) {
            leftArm = FindObjectsOfType<ArmDevice>().FirstOrDefault(val => val.Name.ToLower().Contains("left"));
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


        Vector2 keyMove = Vector2.zero; 
        if (Input.GetKey(KeyCode.W)) {
            keyMove.x = 1;
        }
        if (Input.GetKey(KeyCode.A)) {
            keyMove.y = -1;
        }
        if (Input.GetKey(KeyCode.S)) {
            keyMove.x = -1;
        }
        if (Input.GetKey(KeyCode.D)) {
            keyMove.y = 1;
        }

        if (keyMove != Vector2.zero) {
            if (runnerCoroutine == null) {
                runnerCoroutine = StartCoroutine(SendRunnerCommand(keyMove));
            }
        } else {
            runnerCoroutine = null;
        }


      

    }


    public IEnumerator SendRunnerCommand(Vector2 input) {
        while (input != Vector2.zero) {

            yield return Cluster.main.RealtimeCommand(new RealtimeControllCommand<Vector2>(diffController.Id, nameof(DifferentialDriveControler.manualMove), new Vector2(input.y, input.x)));
            yield return new WaitForSeconds(0.1f);
        }
        yield return Cluster.main.RealtimeCommand(new RealtimeControllCommand<Vector2>(diffController.Id, nameof(DifferentialDriveControler.manualMove), Vector2.zero));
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
                yield return Cluster.main.RealtimeCommand(new RealtimeControllCommand<JointAngles>(arm.Id, nameof(ArmDevice.jointVelocities), jointAngles));

            } else {
                break;
            }
            yield return new WaitForSeconds(0.01f);
        }
        yield return Cluster.main.RealtimeCommand(new RealtimeControllCommand<JointAngles>(arm.Id, nameof(ArmDevice.jointVelocities), new JointAngles()));
    }

}
