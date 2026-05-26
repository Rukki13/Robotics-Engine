using System;
using UnityEngine;

public class CustomPositionEditor : CustomRobotEditor<EnvironmentPosition>
{
    private EnvironmentView.UIInput _currentInput = null;

    private EnvironmentPath _path = null;

    // Gets called before the editor is removed
    public override void OnHide()
    {
        base.OnHide();
        _path = null;
    }

    // Gets called with current UI input, as long as editor exists.
    public override bool OnInput(EnvironmentView.UIInput input)
    {
        _currentInput = input;
        if (_currentInput.primaryClick)
        {
            RobotBehaviour rb = EnvironmentView.main.OnClick();
            if (rb != null && rb is EnvironmentPosition ep)
            {
                Debug.Log($"CLICKED {ep.Name}");

                if (_path == null)
                {
                    if (!target.robotTransform.parent.TryGetComponent<EnvironmentObject>(out var parentObject))
                    {
                        Debug.LogError($"No parent found :(");
                        return false;
                    }

                    EnvironmentObject result = EnvironmentManager.main.activeEnvironment.CreateEnvironmentObject(
                    typeof(EnvironmentPath), $"Path {target.Name}", parentObject,
                    Vector3.zero, Quaternion.identity,
                    delegate (RobotEnvironment.EnvironmentCommit commit, bool success)
                    {
                        if (success)
                        {
                            Debug.Log($"Created new path from {target.Name}");
                        }
                        else
                        {
                            Debug.Log($"Could not creat new path from {target.Name}");
                        }
                    });

                    _path = result as EnvironmentPath;
                    _path.AddPathNode(target);
                    _path.AddPathNode(ep);
                }
                else
                {
                    _path.AddPathNode(ep);
                }

                return true;
            }
        }
        return false;
    }


    public void SetToClosestAgv() {
        var rt = EnvironmentManager.main.activeEnvironment.robotTransform.FindComponentInChildren<RobotConrigurationRoot>().robotTransform;
        target.position = rt.position.AsVector2();
        target.rotation = rt.rotation.eulerAngles.y;
        target.SetDirty();
    }

    // Gets called when the editor shows up
    public override void OnShow()
    {
        base.OnShow();
    }

    public override bool RequestHide()
    {
        // TODO: This gets called when the UI wants the editor to go away, so make sure that
        // no input gets lost, or that at least the user gets informed about the lost input.
        return true;
    }
}
