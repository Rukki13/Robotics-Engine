using System.Collections;
using UnityEngine;

public class RealtimeJoystick : UICompnentRealtimeControllField<Vector2>
{
    public Joystick joystick;
    private Coroutine controllCoroutine;

    public override void Initialize(RobotBehaviour component, VarInfo field)
    {
        base.Initialize(component, field);
    }

    void Update()
    {
        if (joystick.dragging && controllCoroutine == null)
        {
            Debug.Log("Joystick");
            controllCoroutine = StartCoroutine(SendCommand());
        }
    }

    public IEnumerator SendCommand()
    {
        while (joystick.dragging)
        {
            yield return AgvClient.main.RealtimeCommand(new RealtimeControllCommand<Vector2>(component.id, fielName, new Vector2(joystick.inputValue.y, joystick.inputValue.x)));
            yield return new WaitForSeconds(0.1f);
        }
        yield return AgvClient.main.RealtimeCommand(new RealtimeControllCommand<Vector2>(component.id, fielName, Vector2.zero));
        controllCoroutine = null;
    }
}
