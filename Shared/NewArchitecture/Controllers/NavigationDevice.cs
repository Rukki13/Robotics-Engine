using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using TruOS.Shared;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Profiling;



public interface INavigationDriver : IDriver {
    public void MoveTo(Transformation targetPose, float timeout);
    public void DockTo(EnvironmentMarker targetMarker, float timeout);
    public void Undock();
    public void MoveRelative(float distance);
    public void MoveOnPath(List<Vector2> positions, bool backward);

}

    public  class GlobalPlanner {

}


public class LocalPlanner {

}

public class NavigationDevice : RobotDevice {
    
    public INavigationDriver navigationDriver { get { return driver as INavigationDriver; } }


    [Configurable]
    public AMRController amr;
    [Persistent]
    [Realtime(Realtime.RealtimeLevel.Always)]
    public EnvironmentMarker dockedMarker;


    [Configurable]
    public List<LidarDevice> lidarDevices = new List<LidarDevice>();

    [Realtime(Realtime.RealtimeLevel.Always)]
    public List<Vector2> pathPoints = new List<Vector2>();



    public RobotBounds mask;
    [Configurable]
    public RobotBounds minMask;

    [Configurable]
    public RobotBoundsController bounds;

    [ExportFunction("MoveTo")]
    public void MoveTo([ExportParameter("Target Position")] EnvironmentPosition environmentPosition, [ExportParameter("timeout", ExportParameter.DisplayType.Default, detail = true, defaultValue = 1000.0f)] float timeout) {

        navigationDriver.MoveTo(new Transformation(environmentPosition.robotTransform.position, environmentPosition.robotTransform.rotation.eulerAngles), timeout);
    }
    [ExportFunction("MoveToCustom")]
    public void MoveToCustom([ExportParameter("Target Pose")] Transformation targetPose, [ExportParameter("timeout", ExportParameter.DisplayType.Default, detail = true, defaultValue = 1000.0f)] float timeout) {

        navigationDriver.MoveTo(targetPose, timeout);
    }


    [ExportFunction("MoveRelative")]
    public void MoveRelative(float distance) {
        var configRootTransform = robotTransform.FindComponentInParents<RobotConrigurationRoot>().robotTransform;
        navigationDriver.MoveOnPath(new List<Vector2>() { configRootTransform.position.AsVector2(), (configRootTransform.position + (configRootTransform.rotation * Vector3.forward * distance)).AsVector2() }, distance < 0);
    }

    [ExportFunction("DockTo")]
    public void DockTo([ExportParameter("Target Marker")] EnvironmentMarker marker, [ExportParameter("timeout", ExportParameter.DisplayType.Default, detail = true, defaultValue = 1000.0f)] float timeout) {
#if ROBOT
        navigationDriver.DockTo(marker, timeout);
#endif
    }

    [ExportFunction("Undock")]
    public void Undock() {
#if ROBOT
        if (dockedMarker != null) {

            float undockDist = (dockedMarker.targetPosition.robotTransform.localPosition - dockedMarker.entryPosition.robotTransform.localPosition).magnitude;
            if (dockedMarker.targetPosition.robotTransform.localRotation.eulerAngles.y > 90) {
                navigationDriver.MoveRelative(-undockDist);
            } else {
                navigationDriver.MoveRelative(undockDist);
            }
            dockedMarker = null;
        }
#endif
    }


    [ExportFunction("Clear Docked Marker")]
    public void ClearDockedMarker() {

#if ROBOT
        dockedMarker = null;
#endif
    }



    void Update() {


#if ROBOT
        

        for (int i = 0; i < pathPoints.Count - 1; i++) {
            Debug.DrawLine(pathPoints[i].AsVector3(), pathPoints[i + 1].AsVector3());
        }


        // ObstacleTracking();
#endif

        if (previewMesh != null) {
            Graphics.DrawMesh(previewMesh, Matrix4x4.Translate(new Vector3(0, 0.01f, 0)), EnvironmentPrefabs.main.pointsMaterial, 0);
        }
    }




    Mesh previewMesh;

    public override void OnReltimeUpdate() {
        base.OnReltimeUpdate();
        if (previewMesh == null) {
            previewMesh = new Mesh();

        }
        previewMesh.Clear();
        float y = transform.position.y;
        previewMesh.vertices = pathPoints.Select(val => val.AsVector3()).ToArray();
        previewMesh.SetIndices(Enumerable.Range(0, previewMesh.vertexCount).ToArray(), MeshTopology.Lines, 0);
    }


}