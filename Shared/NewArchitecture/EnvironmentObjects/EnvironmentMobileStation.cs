using TruOS.Shared;
using UnityEngine;


[EnvironmentObjectCreateMenuAttr("Hook/MobileStation")]
public class EnvironmentMobileStation : EnvironmentObject2D, IBoundsSupplier {

    [Configurable]
    public EnvironmentMarker marker;

    [Configurable]
    public Vector3 size;

    RobotBounds IBoundsSupplier.bounds { get { return RobotBounds.FromSizeOffset(size, new Vector3(0, size.y * 0.5f,0)); } }

    public EnvironmentMobileStation() {


    }



    public void Update() {
        //transform.position = position;
        //transform.rotation = Quaternion.Euler(rotation);
    }

    public override void SetDirty() {
        base.SetDirty();
        robotTransform.SetDirty();
    }


}