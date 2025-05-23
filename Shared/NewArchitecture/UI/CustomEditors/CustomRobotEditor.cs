using System;
using System.Collections;
using UnityEngine;

public abstract class CustomRobotEditor : MonoBehaviour {

    public Sprite icon;

    public virtual Type targetType { get { return null; } }


    public bool IsValidFor(RobotComponent queryComponent) {
        return targetType.IsAssignableFrom(queryComponent.GetType());
    }


    public RobotComponent _target;
    public virtual bool OnInput(EnvironmentView.UIInput input) {

        return false;
    }

    public void Show(RobotComponent target) {
        _target = target;
        OnShow();
    }




    public virtual void OnShow() { }
    public virtual void OnHide() { }


    public abstract bool RequestHide();


}
public abstract class CustomRobotEditor<T> : CustomRobotEditor where T : RobotComponent {

    public override Type targetType { get { return typeof(T); } }

    

    public T target { get { return _target as T; } }


}
