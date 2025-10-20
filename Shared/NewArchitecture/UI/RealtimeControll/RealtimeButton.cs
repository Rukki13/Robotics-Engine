using System;
using UnityEngine.UI;

public class RealtimeButton : UICompnentRealtimeControllField<Action>
{
    public Button theButton;

    public override void Initialize(RobotBehaviour component, VarInfo field)
    {
        base.Initialize(component, field);

        if (field.GetValue(component) is Action ac)
        {
            theButton.onClick.AddListener(() => { ac.Invoke(); });
        }
    }
}
