using UnityEngine;
using System.Collections.Generic;
using System.Linq;

public class RobotTransform : RobotComponent
{
    [Configurable]
    public Vector3 localPosition { get { return transform.localPosition; } set { transform.localPosition = value; } }
    [Configurable]
    public Quaternion localRotation { get { return transform.localRotation; } set { transform.localRotation = value; } }
    [Configurable]
    public RobotComponent parent { get { return transform.parent?.GetComponent<RobotTransform>();  } set { transform.parent = value?.transform; } }


    public RobotTransform() {
        initializationOrder = -1000;
    }

    public override void Initialize() {
        base.Initialize();
        gameObject.name = name;
        _parent = transform.parent?.GetComponent<RobotTransform>();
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
        SetDirty();

        
    }
    internal RobotTransform _parent;
    internal List<RobotTransform> _children = new List<RobotTransform>();

    internal List<RobotBehaviour> _components = new List<RobotBehaviour>();

   
    internal void _AddRobotComponent(RobotBehaviour component) {
        lock (_components) {
            _components.Add(component);
        }
    }
    internal void _RemoveRobotComponent(RobotBehaviour component) {
        lock (_components) {
            _components.Remove(component);
        }
    }


    internal void _RemoveChild(RobotTransform child) {
        lock (_children) {
            _children.Remove(child);
        }
    }
    internal void _AddChild(RobotTransform child) {
        lock (_children) {
            _children.Add(child);
        }
    }


    public T FindComponent<T>() where T : RobotBehaviour {
        lock (_components) {
            
            return _components.FirstOrDefault(val => val.GetType() == typeof(T)) as T;
        }
    }
    public T[] FindComponents<T>() where T : RobotBehaviour {
        lock (_components) {
            return _components.Where(val => val.GetType() == typeof(T)).Cast<T>().ToArray();
        }
    }

    public T[] FindComponentsInChildren<T>() where T : RobotBehaviour {
        return _FindComponentsInChildren<T>().ToArray();
    }
    protected IEnumerable<T> _FindComponentsInChildren<T>() where T : RobotBehaviour {
        lock (_components) {
            var result = _components.Where(val => val.GetType() == typeof(T)).Cast<T>();
            for (int i = 0; i < _children.Count; i++) {
                result = result.Concat(_children[i]._FindComponentsInChildren<T>());
            }
            return result;
        }
    }


    public override void OnDestroy() {
        base.OnDestroy();
        _parent?._RemoveChild(this);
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

