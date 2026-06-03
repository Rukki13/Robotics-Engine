using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using static UnityEngine.Networking.UnityWebRequest;
using System;
using TruOS.Features;
[ExecuteInEditMode]
[DisallowMultipleComponent]
public class RobotTransform : RobotObject
{
    public bool debugBreak;

    [Configurable]
    public Vector3 localPosition;
    [Configurable]
    public Quaternion localRotation = Quaternion.identity;

    public Vector3 position { get { GetGlobalTransformation(out var pos, out _); return pos; } }
    public Quaternion rotation { get { GetGlobalTransformation(out _, out var rot); return rot; } }


    public Vector3 forward { get { return rotation * Vector3.forward; } }
    public Vector3 backward { get { return rotation * Vector3.down; } }
    public Vector3 right { get { return rotation * Vector3.right; } }
    public Vector3 left { get { return rotation * Vector3.left; } }
    public Vector3 up { get { return rotation * Vector3.up; } }
    public Vector3 down { get { return rotation * Vector3.down; } }


    public Matrix4x4 worldToLocalMatrix { get { GetGlobalTransformation(out var pos, out var rot); return localToWorldMatrix.inverse; } }
    public Matrix4x4 localToWorldMatrix { get { GetGlobalTransformation(out var pos, out var rot); return Matrix4x4.TRS(pos, rot, Vector3.one); } }

    public List<RobotTransform> children { get { return _children.ToList(); } }
    public List<RobotBehaviour> components { get { return _components.ToList(); } }

    internal List<RobotTransform> _children = new List<RobotTransform>();
    internal List<RobotBehaviour> _components = new List<RobotBehaviour>();

    private object componentsLock = new object();
    private object childdrenLock = new object();


    public RobotTransform()
    {
        InitializationOrder = -1000;
    }

    public override void Initialize()
    {
        base.Initialize();
        gameObject.name = Name;
        transform.parent = parent?.transform;
        parent?._AddChild(this);
        transform.localPosition = localPosition;
        transform.localRotation = localRotation;
        for (int i = 0; i < transform.childCount; i++)
        {
            var currentChild = transform.GetChild(i).GetComponent<RobotTransform>();
            if (currentChild != null)
            {
                _AddChild(currentChild);
            }
        }
    }



    //[Configurable]
    internal RobotTransform parent;

    public void SetParent(RobotTransform newParent)
    {
        GetGlobalTransformation(out var oldpos, out var oldrot);
        var wm = localToWorldMatrix;
        parent?._RemoveChild(this);
        parent = newParent;

        if (newParent != null)
        {
            parent._AddChild(this);
            Matrix4x4 pl2w = newParent.localToWorldMatrix;
            Matrix4x4 newParentWorldToLocal = pl2w.inverse;

            // Combine matrices: child's transform relative to new parent
            Matrix4x4 localMatrix = newParentWorldToLocal * localToWorldMatrix;
            newParent.GetGlobalTransformation(out var ppos, out var prot);

            localPosition = Quaternion.Inverse(prot) * (oldpos - ppos);
            localRotation = oldrot * Quaternion.Inverse(prot);

            Debug.Log("Reparent new pos \n" + localPosition + "\n" + localToWorldMatrix.GetPosition() + "\n" + pl2w.GetPosition());
        }

        PlayerLoopActionManager.main.AddPlayerLoopAction(delegate ()
        {
            transform.parent = newParent?.transform;
            SetDirty();
        });

    }



    protected override void Update()
    {
        base.Update();

        if (debugBreak)
        {
            debugBreak = false;
        }

        if (!Application.isPlaying)
        {
            localPosition = transform.localPosition;
            localRotation = transform.localRotation;
        }
        else
        {
            if (transform.localPosition != localPosition)
            {
                transform.localPosition = localPosition;
            }
            if (transform.localRotation != localRotation)
            {
                transform.localRotation = localRotation;
            }
        }
    }


    public void OnHandleChange(RobotTransformHandle handle)
    {
        transform.position = handle.transformHandleModel.transform.position;
        transform.rotation = handle.transformHandleModel.transform.rotation;
        robotTransform.localPosition = transform.localPosition;
        robotTransform.localRotation = transform.localRotation;
        SetDirty();
    }



    private void GetGlobalTransformation(out Vector3 globalPos, out Quaternion globalRot)
    {
        if (parent == null)
        {
            globalPos = localPosition;
            globalRot = localRotation;
        }
        else
        {
            parent.GetGlobalTransformation(out var parentPos, out var parentRot);
            globalPos = parentPos + parentRot * localPosition;
            globalRot = parentRot * localRotation;
        }
    }


    internal void _AddRobotComponent(RobotBehaviour component)
    {
        lock (componentsLock)
        {
            if (!_components.Contains(component))
            {
                _components.Add(component);
            }
        }
    }
    internal void _RemoveRobotComponent(RobotBehaviour component)
    {
        lock (componentsLock)
        {
            _components.Remove(component);
        }
    }


    internal void _RemoveChild(RobotTransform child)
    {
        lock (childdrenLock)
        {
            _children.Remove(child);
        }
    }
    internal void _AddChild(RobotTransform child)
    {
        lock (childdrenLock)
        {
            if (!_children.Contains(child))
            {
                _children.Add(child);
            }
        }
    }


    public T FindComponent<T>() where T : RobotBehaviour
    {
        lock (componentsLock)
        {
            return _components.FirstOrDefault(val => typeof(T).IsAssignableFrom(val.GetType())) as T;
        }
    }
    public T[] FindComponents<T>() where T : RobotBehaviour
    {
        lock (componentsLock)
        {
            return _components.Where(val => typeof(T).IsAssignableFrom(val.GetType())).Cast<T>().ToArray();
        }
    }

    public RobotBehaviour[] FindComponents(Type type)
    {
        lock (componentsLock)
        {
            return _components.Where(val => type.IsAssignableFrom(val.GetType())).ToArray();
        }
    }
    public T FindComponentInParents<T>() where T : RobotBehaviour
    {
        return _FindComponentInParents<T>();
    }

    private T _FindComponentInParents<T>() where T : RobotBehaviour
    {
        var result = FindComponent<T>();

        if (result == null)
        {
            if (parent != null)
            {
                result = parent._FindComponentInParents<T>();
            }
        }
        return result;
    }



    public T FindComponentInChildren<T>() where T : RobotBehaviour
    {
        var result = FindComponent<T>();
        for (int i = 0; i < _children.Count && result == null; i++)
        {
            result = _children[i].FindComponentInChildren<T>();
        }
        return result;
    }
    public T[] FindComponentsInChildren<T>() where T : RobotBehaviour
    {
        return _FindComponentsInChildren<T>().ToArray();
    }
    private IEnumerable<T> _FindComponentsInChildren<T>() where T : RobotBehaviour
    {
        var result = FindComponents<T>().AsEnumerable();
        for (int i = 0; i < _children.Count; i++)
        {
            result = result.Concat(_children[i]._FindComponentsInChildren<T>());
        }
        return result;
    }

    public RobotBehaviour[] FindComponentsInChildren(Type type)
    {
        return _FindComponentsInChildren(type).ToArray();
    }
    private IEnumerable<RobotBehaviour> _FindComponentsInChildren(Type type)
    {
        var result = FindComponents(type).AsEnumerable();
        for (int i = 0; i < _children.Count; i++)
        {
            result = result.Concat(_children[i]._FindComponentsInChildren(type));
        }
        return result;
    }



    protected override void OnDestroy()
    {
        base.OnDestroy();
        parent?._RemoveChild(this);
    }


    [UnityEngine.ContextMenu("Use GameObject Name")]
    private void Editor_UseGameObjectName()
    {
        Name = gameObject.name;
    }



    //continue here
    //TODO to push first get lastcommitid then send new commit with commitid as prevcommit. only if lastcommitid is equal to prevcommitid it is accepted else the new lastcommit id is sent back



}

