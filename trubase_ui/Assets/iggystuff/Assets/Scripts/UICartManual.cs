using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class UICartManual : MonoBehaviour
{

    public UIJoystick xyLin;
    public UISlider zLin;
    public UIJoystick xyRot;
    public UISlider zRot;
    public Transformation trans;
   

 

    ArmDevice arm;
    public string armName;
    // Start is called before the first frame update
  
    Coroutine cartCorotuine;
    // Update is called once per frame
    void Update() {
        trans.translation = new Vector3(xyLin.input.y, zLin.Value, xyLin.input.x) * 0.2f;
        trans.rotation = new Vector3(xyRot.input.x, zRot.Value, xyRot.input.y) * 100;
        if (arm == null) {
            arm = FindObjectsOfType<ArmDevice>().FirstOrDefault(val => val.name.ToLower().Contains(armName));
            return;
        }
        
        if (trans.translation != Vector3.zero || trans.rotation != Vector3.zero) {
            if (cartCorotuine == null) {
                cartCorotuine = StartCoroutine(SendCartCommand());
            }
        } else {
            cartCorotuine = null;
        }

    }



    public IEnumerator SendCartCommand() {
        while (trans.translation != Vector3.zero || trans.rotation != Vector3.zero) {
            yield return AgvClient.main.RealtimeCommand(new RealtimeControllCommand<Transformation>(arm.id, nameof(ArmDevice.tcpVelocity), trans));
            yield return new WaitForSeconds(0.01f);
        }
        yield return AgvClient.main.RealtimeCommand(new RealtimeControllCommand<Transformation>(arm.id, nameof(ArmDevice.tcpVelocity), new Transformation()));
    }

}
