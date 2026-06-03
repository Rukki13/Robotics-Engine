public abstract class RobotBehaviour : RobotObject
{
    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (_robotTransform)
            _robotTransform._RemoveRobotComponent(this);
    }

    public override void Initialize()
    {
        base.Initialize();

        if (_robotTransform)
            _robotTransform._AddRobotComponent(this);
    }

    public virtual void StopExecution()
    { }
}