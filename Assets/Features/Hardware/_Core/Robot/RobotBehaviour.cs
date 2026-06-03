public abstract class RobotBehaviour : RobotObject
{
    public RobotConrigurationRoot ConfigurationRoot { get { return _conrigurationRoot; } }

    private RobotConrigurationRoot _conrigurationRoot;

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (_robotTransform)
            _robotTransform._RemoveRobotComponent(this);
    }

    public override void Initialize()
    {
        base.Initialize();

        if (RealtimeControllManager.main)
            RealtimeControllManager.main.AddRealtimeInfo(this);
        if (_robotTransform)
            _robotTransform._AddRobotComponent(this);
            
        _conrigurationRoot = robotTransform.FindComponentInParents<RobotConrigurationRoot>();
    }

    public virtual void StopExecution()
    { }
}