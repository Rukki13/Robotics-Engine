using System;
using UnityEngine;



[Serializable]
public struct JogCommand
{
    public float position;
    public float velocity;
    public float acceleration;

    public JogCommand(float velocity, float acceleration) : this()
    {
        this.velocity = velocity;
        this.acceleration = acceleration;
    }

    public JogCommand(float position, float velocity, float acceleration)
    {
        this.position = position;
        this.velocity = velocity;
        this.acceleration = acceleration;
    }
}




[Serializable]
public class JogControll
{
    public float value;
    public Range2D limits;
    public float target;

    public JogControll(float value, Range2D limits)
    {
        this.value = value;
        this.limits = limits;
        //this.target = target;
    }

    public JogControll(float target)
    {
        this.target = target;
    }
}

[Serializable]
public struct Range2D
{
    public float min;
    public float max;
}

public class LinearAxisDevice : RobotDevice
{
    public ILinearAxisDriver linearAxisDriver { get { return driver as ILinearAxisDriver; } }

    [Realtime(Realtime.RealtimeLevel.Always)]
    public float position;
    [Realtime(Realtime.RealtimeLevel.Always)]
    public float velocity;
    [Configurable]
    public Vector3 axis;
    [Configurable]
    public Range2D limits;

    [RealtimeControll("Jog", ValueDisplayType.Default, delayCutoff = 0.3f)]
    public JogControll jog { get { return new JogControll(position, limits); } set { if (ownership == Ownership.Local) { linearAxisDriver.velocityJog = new JogCommand(value.target, 1); jogStopwatch.Restart(); } } }

    System.Diagnostics.Stopwatch jogStopwatch = new System.Diagnostics.Stopwatch();

    [ExportFunction("Goto")]
    public void MoveTo(float pos)
    {
        linearAxisDriver.GotoPosition(Mathf.Clamp(pos, limits.min, limits.max));
    }


    [ExportFunction("GotoRelative")]
    public void MoveToRelative(float pos) {
        linearAxisDriver.GotoPositionRelative(pos);
    }

    [ExportFunction("Reference")]
    public void Reference()
    {
        linearAxisDriver.Homing();
    }

    [ExportFunction("GetPosition")]
    public float GetPosition()
    {
        return position;
    }

    protected override void Update()
    {
        base.Update();
        robotTransform.localPosition = position * axis;

        if (jogStopwatch.IsRunning)
        {
            if (jogStopwatch.ElapsedMilliseconds > 300)
            {
                jogStopwatch.Stop();
                linearAxisDriver.velocityJog = new JogCommand();
            }
        }
    }
}

public interface ILinearAxisDriver
{
    public JogCommand velocityJog { set; }
    public JogCommand positionJog { set; }

    void Homing();

    void GotoPosition(float bla);
    void GotoPositionRelative(float bla);
}
