using System;

[Serializable]
public class RobotError
{
    public string id;
    public RobotBehaviour RobotBehaviour;
    public string Message;
    public string Details;

    public bool IsCleared { get; private set; }
    public Action OnClear;

    public RobotError() { }

    public RobotError(RobotBehaviour behaviour, Exception e, Action onClear = null)
        : this(behaviour, e.Message, e.StackTrace, onClear) { }

    public RobotError(RobotBehaviour behaviour, string message, string details, Action onClear = null)
    {
        id = Guid.NewGuid().ToString();
        RobotBehaviour = behaviour;
        Message = message;
        Details = details;
        OnClear = onClear;
        behaviour.ConfigurationRoot.errors.Add(this);
    }

    public void Clear()
    {
        if (IsCleared) return;

        IsCleared = true;
        RobotBehaviour.ConfigurationRoot.errors.Remove(this);
        OnClear?.Invoke();
    }
}