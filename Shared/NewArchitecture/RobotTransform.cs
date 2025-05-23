using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using static UnityEngine.Networking.UnityWebRequest;
using System;
[ExecuteInEditMode]
[DisallowMultipleComponent]
public class RobotTransform : RobotComponent
{

    public Vector3 debugGlobalPos;
    public bool debugBreak;

    [Configurable]
    public Vector3 localPosition;
    [Configurable]
    public Quaternion localRotation = Quaternion.identity;
    public Vector3 forward { get { GetGlobalTransformation(out _, out var rot); return rot * Vector3.forward; } }

    public Vector3 position { get { GetGlobalTransformation(out var pos, out _); return pos; } }
    public Quaternion rotation { get { GetGlobalTransformation(out _, out var rot); return rot; } }

    public Matrix4x4 worldToLocalMatrix { get { GetGlobalTransformation(out var pos, out var rot); return localToWorldMatrix.inverse; } }
    public Matrix4x4 localToWorldMatrix { get { GetGlobalTransformation(out var pos, out var rot); return Matrix4x4.TRS(pos, rot, Vector3.one); } }

    void CalcGlobalPosition(out Vector3 globalPos, out Quaternion globalRot) {
        globalPos = new Vector3();
        globalRot = Quaternion.identity;

        List<RobotComponent> parents = new List<RobotComponent>();

    }
    public void GetGlobalTransformation(out Vector3 globalPos, out Quaternion globalRot) {

        if(parent == null) {
            globalPos = localPosition;
            globalRot = localRotation;
        } else {
            parent.GetGlobalTransformation(out var parentPos, out var parentRot);
            globalPos = parentPos + parentRot * localPosition;
            globalRot = parentRot * localRotation;
        }
    }



    [Configurable]
    internal RobotTransform parent;

    public void SetParent(RobotTransform newParent) {
        GetGlobalTransformation(out var oldpos, out var oldrot);
        var wm = localToWorldMatrix;
        parent?._RemoveChild(this);
        parent = newParent;

        if(newParent != null) {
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

        PlayerLoopActionManager.main.AddPlayerLoopAction(delegate () {
            transform.parent = newParent?.transform;
            SetDirty();
        });

    }


    public RobotTransform() {
        initializationOrder = -1000;
    }

    

    protected override void Update() {
        if (!Application.isPlaying) {
            localPosition = transform.localPosition;
            localRotation = transform.localRotation;
        }

        base.Update();
        if(transform.localPosition != localPosition) {
            transform.localPosition = localPosition;
        }
        if (transform.localRotation != localRotation) {
            transform.localRotation = localRotation;
        }


        if (debugBreak) {
            debugBreak = false;
        }
        //GetGlobalTransformation(out debugGlobalPos, out _);


    }

    public override void Initialize() {
        base.Initialize();
        gameObject.name = name;
        transform.parent = parent?.transform;
        parent?._AddChild(this);
        transform.localPosition = localPosition;
        transform.localRotation = localRotation;
        for (int i = 0; i < transform.childCount; i++) {
            var currentChild = transform.GetChild(i).GetComponent<RobotTransform>();
            if (currentChild != null) {
                _AddChild(currentChild);
            }
        }
    }


    public void OnHandleChange(RobotTransformHandle handle) {
        transform.position = handle.transformHandleModel.transform.position;
        transform.rotation = handle.transformHandleModel.transform.rotation;
        robotTransform.localPosition = transform.localPosition;
        robotTransform.localRotation = transform.localRotation;
        SetDirty();

        
    }
    internal List<RobotTransform> _children = new List<RobotTransform>();

    internal List<RobotBehaviour> _components = new List<RobotBehaviour>();

    private object componentsLock = new object();
    private object childdrenLock = new object();
    internal void _AddRobotComponent(RobotBehaviour component) {
        lock (componentsLock) {
            if (!_components.Contains(component)) {
                _components.Add(component);
            }
        }
    }
    internal void _RemoveRobotComponent(RobotBehaviour component) {
        lock (componentsLock) {
            _components.Remove(component);
        }
    }


    internal void _RemoveChild(RobotTransform child) {
        lock (childdrenLock) {
            _children.Remove(child);
        }
    }
    internal void _AddChild(RobotTransform child) {
        lock (childdrenLock) {
            if (!_children.Contains(this)) {
                _children.Add(child);
            }
        }
    }


    public T FindComponent<T>() where T : RobotBehaviour {
        lock (componentsLock) {
            return _components.FirstOrDefault(val => typeof(T).IsAssignableFrom(val.GetType())) as T;
        }
    }
    public T[] FindComponents<T>() where T : RobotBehaviour {
        lock (componentsLock) {
            return _components.Where(val => typeof(T).IsAssignableFrom(val.GetType())).Cast<T>().ToArray();
        }
    }

    public RobotBehaviour[] FindComponents(Type type) {
        lock (componentsLock) {
            return _components.Where(val => type.IsAssignableFrom(val.GetType())).ToArray();
        }
    }
    public T FindComponentInParents<T>() where T : RobotBehaviour {
        return _FindComponentInParents<T>();
    }

    private T _FindComponentInParents<T>() where T : RobotBehaviour {
        var result = FindComponent<T>();

        if (result == null) {
            if (parent != null) {
                result = parent._FindComponentInParents<T>();
            }
        }
        return result;
    }



    public T FindComponentInChildren<T>() where T : RobotBehaviour {
        var result = FindComponent<T>();
        for (int i = 0; i < _children.Count && result == null; i++) {
            result = _children[i].FindComponentInChildren<T>();
        }
        return result;
    }
    public T[] FindComponentsInChildren<T>() where T : RobotBehaviour {
        return _FindComponentsInChildren<T>().ToArray();
    }
    private IEnumerable<T> _FindComponentsInChildren<T>() where T : RobotBehaviour {
        var result = FindComponents<T>().AsEnumerable();
        for (int i = 0; i < _children.Count; i++) {
            result = result.Concat(_children[i]._FindComponentsInChildren<T>());
        }
        return result;
    }

    public RobotBehaviour[] FindComponentsInChildren(Type type) {
        return _FindComponentsInChildren(type).ToArray();
    }
    private IEnumerable<RobotBehaviour> _FindComponentsInChildren(Type type) {
        var result = FindComponents(type).AsEnumerable();
        for (int i = 0; i < _children.Count; i++) {
            result = result.Concat(_children[i]._FindComponentsInChildren(type));
        }
        return result;
    }

    protected override void OnDestroy() {
        base.OnDestroy();
        parent?._RemoveChild(this);
    }



    //continue here
    //
    //delete robotcomponent
    //
    //instantiation of evnironment 
    //seperate files for each component/transform
    //
    //files have name with type eg robottransform_1061c8df-e07d-4fc4-b7b0-1d7af3792ec4.json
    //
    //first instantiate transforms
    //then components 
    //
    //
    //to push first get lastcommitid then send new commit with commitid as prevcommit. only if lastcommitid is equal to prevcommitid it is accepted else the new lastcommit id is sent back



}

