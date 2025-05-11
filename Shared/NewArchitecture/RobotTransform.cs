using UnityEngine;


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
    }


    public void OnHandleChange(RobotTransformHandle handle) {
        transform.position = handle.transformHandleModel.transform.position;
        transform.rotation = handle.transformHandleModel.transform.rotation;
        SetDirty();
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

