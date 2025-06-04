
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

public class RealtimeJogSlider : UICompnentRealtimeControllField<JogControll> {


    public Slider slider;
    public UIButtonPad negativeButton;
    public UIButtonPad positiveButton;

    public override void Initialize(RobotBehaviour component, VarInfo field) {
        base.Initialize(component, field);
        var val = field.GetValue(component) as JogControll;
        slider.minValue = val.limits.min;
        slider.maxValue = val.limits.max;
        slider.value = val.value;
    }

    void Update() {
        var val = fieldInfo.GetValue(component) as JogControll;
        slider.value = val.value;

        if ((negativeButton.buttonPressed || positiveButton.buttonPressed) && controllCoroutine == null) {
            Debug.Log("Joystick");
            controllCoroutine = StartCoroutine(SendCommand());
        }
    }
    Coroutine controllCoroutine;
   public IEnumerator SendCommand() {
       while (negativeButton.buttonPressed || positiveButton.buttonPressed) {
       
           yield return AgvClient.main.RealtimeCommand(new RealtimeControllCommand<JogControll>(component.id, fielName, new JogControll(negativeButton.buttonPressed ? -1 : 1)));
           yield return new WaitForSeconds(0.1f);
       }
       yield return AgvClient.main.RealtimeCommand(new RealtimeControllCommand<JogControll>(component.id, fielName, new JogControll(0)));
       controllCoroutine = null;
   }


}
