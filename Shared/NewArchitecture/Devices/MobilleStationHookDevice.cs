using System;
using System.Threading;
using TruOS.Shared;
using UnityEngine;

public class MobilleStationHookDevice : HookDevice {


    [Persistent]
    public EnvironmentMobileStation dockedMobileStation;



    NavigationDevice navigation;
    
    public override void Initialize() {
        base.Initialize();
        OperationState = OperationState.Ready;


        //Just for safety 
        if(dockedMobileStation == null) {
            dockedMobileStation = GetComponentInChildren<EnvironmentMobileStation>();
        }
        hookOpenPosition = new Transformation(robotTransform.position, robotTransform.rotation.eulerAngles);
    }

    [Persistent]
    public Transformation hookOpenPosition;




    bool _extended;
    protected override void Update() {
        base.Update();
        if (OperationState != OperationState.Ready) { return; }
        if (driver.OperationState != OperationState.Ready) { return; }


        if (navigation == null) {
            navigation = robotTransform.FindComponentInParents<RobotConrigurationRoot>().robotTransform.FindComponentInChildren<NavigationDevice>();

        }
        if (extended) {
            hookOpenPosition = new Transformation(robotTransform.position, robotTransform.rotation.eulerAngles);
        }



        if (dockedMobileStation != null) {

            if (navigation != null) {
                navigation.mask = (dockedMobileStation as IBoundsSupplier).bounds;
            }
            if (!extended) {
                var root = robotTransform.FindComponentInParents<RobotConrigurationRoot>();
                if ((hookOpenPosition.translation - root.robotTransform.position).magnitude > 0.5f) {

                    Debug.Log("Custom release Mobile station");
                    var newParent = robotTransform.FindComponentInParents<EnvironmentMap>().robotTransform;
                    dockedMobileStation.robotTransform.SetParent(newParent);
                    var oldpos = newParent.position;
                    var oldrot = newParent.rotation;

                    var ppos = newParent.position;
                    var prot = newParent.rotation;
                    dockedMobileStation.robotTransform.localPosition = Quaternion.Inverse(prot) * (oldpos - ppos);
                    dockedMobileStation.robotTransform.localRotation = Quaternion.Euler(hookOpenPosition.rotation) * Quaternion.Inverse(prot);
                    dockedMobileStation.robotTransform.localPosition.y = 0;

                    dockedMobileStation.robotTransform.SetDirty();
                    dockedMobileStation = null;
                }
            }
        } else {
            if (navigation != null) {
                navigation.mask = new RobotBounds();

            }

        }
    }



    [ExportFunction("Dock MobileStation")]
    public void DockMobileStation(EnvironmentMobileStation mobileStation) {
       var navigation = robotTransform.FindComponentInParents<RobotConrigurationRoot>().robotTransform.FindComponentInChildren<NavigationDevice>();
        navigation.DockTo(mobileStation.marker, 10);
        navigation.ClearDockedMarker();
        SetExtended(true);
        mobileStation.robotTransform.SetParent(this.robotTransform);
        mobileStation.robotTransform.localPosition = mobileStation.marker.targetPosition.robotTransform.localPosition;
        mobileStation.robotTransform.localPosition.y = -robotTransform.position.y;
        mobileStation.robotTransform.localRotation = mobileStation.marker.targetPosition.robotTransform.localRotation;
        mobileStation.robotTransform.SetDirty();
        dockedMobileStation = mobileStation;
        navigation.mask = (dockedMobileStation as IBoundsSupplier).bounds;


    }

    [ExportFunction("Unock MobileStation")]
    public void UndockMobileStation() {
        if (dockedMobileStation != null) {
            float undockDist = dockedMobileStation.marker.entryPosition.robotTransform.localPosition.z - dockedMobileStation.marker.targetPosition.robotTransform.localPosition.z;
            dockedMobileStation.robotTransform.SetParent(robotTransform.FindComponentInParents<EnvironmentMap>().robotTransform);
            dockedMobileStation.robotTransform.localPosition.y = 0;
            //dockedMobileStation.robotTransform.localRotation = root.robotTransform.localRotation;
            dockedMobileStation.robotTransform.SetDirty();
            dockedMobileStation = null;

            SetExtended(false);
            var navigation = robotTransform.FindComponentInParents<RobotConrigurationRoot>().robotTransform.FindComponentInChildren<NavigationDevice>();
            navigation.mask = new RobotBounds();
            navigation.MoveRelative(undockDist);

        }
    }
    [ExportFunction("Park MobileStation")]
    public void ParkMobileStation(EnvironmentPosition targetPosition) {
        if (dockedMobileStation != null) {
            var navigation = robotTransform.FindComponentInParents<RobotConrigurationRoot>().robotTransform.FindComponentInChildren<NavigationDevice>();
            float undockDist = dockedMobileStation.marker.entryPosition.robotTransform.localPosition.z - dockedMobileStation.marker.targetPosition.robotTransform.localPosition.z;
            navigation.MoveToCustom(new Transformation(targetPosition.robotTransform.position + targetPosition.robotTransform.rotation * (dockedMobileStation.marker.entryPosition.robotTransform.localPosition - dockedMobileStation.marker.targetPosition.robotTransform.localPosition), targetPosition.robotTransform.rotation.eulerAngles), 10);
            navigation.MoveRelative(-undockDist);
            UndockMobileStation();
        }

    }
    

}


public class HookDevice : RobotDevice {

    public IHookDriver hookDriver { get { return driver as IHookDriver; } }


    [Realtime(Realtime.RealtimeLevel.Always)]
    [RealtimeControll("Extend", ValueDisplayType.Slider)]
    public bool extended;




    public override void Initialize() {
        base.Initialize();
        OperationState = OperationState.Ready;
    }




    protected override void Update() {
        base.Update();
        if (OperationState != OperationState.Ready) { return; }
        if (driver.OperationState != OperationState.Ready) { return; }
        if (Ownership == Ownership.Local) {
            extended = hookDriver.GetExtended();
        }
    }


    [ExportFunction("SetExtended")]
    public virtual void SetExtended(bool extended) {
        hookDriver.SetExtended(extended);


        System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
        while(hookDriver.GetExtended() != extended) {
            Thread.Sleep(10);
            if(sw.ElapsedMilliseconds > 10_000) {
                throw new Exception("Hook Set Extended " + extended + " timed out!");
            }
        }
    }
}


public interface IHookDriver {

    public void SetExtended(bool extended);
    public bool GetExtended();


}