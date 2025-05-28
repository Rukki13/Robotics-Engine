using System;
using System.Collections;
using UnityEngine;

public abstract class CustomRobotEditor : MonoBehaviour {

    public Sprite icon;

    public virtual Type targetType { get { return null; } }


    public bool IsValidFor(RobotBehaviour queryComponent) {
        return targetType.IsAssignableFrom(queryComponent.GetType());
    }


    public RobotBehaviour _target;
    public virtual bool OnInput(EnvironmentView.UIInput input) {

        return false;
    }

    public void Show(RobotBehaviour target) {
        _target = target;
        OnShow();
    }




    public virtual void OnShow() { }
    public virtual void OnHide() { }


    public abstract bool RequestHide();


}
public abstract class CustomRobotEditor<T> : CustomRobotEditor where T : RobotBehaviour {

    public override Type targetType { get { return typeof(T); } }

    

    public T target { get { return _target as T; } }


}
