using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using UnityEngine.UIElements;

public class RunnerModule : AgvModule
{


#if ROBOT

    public Battery battery;
    [ModuleInitializationOrder(100)]
    public override void Initialize() {
        
    }

    protected void Update() {
        base.Update();
        realtimeInfo.batteryPercentage = battery.batteryPercentage;
        realtimeInfo.position = Navigation.NavigationAgent.main.state.position;
        realtimeInfo.rotation = Vector2.SignedAngle(new Vector2(0, 1), Navigation.NavigationAgent.main.state.forward);
        realtimeInfo.charging = battery.isCharging;
        realtimeInfo.laserPointsDownsampled = Navigation.NavigationAgent.main.state.localLaserPointsDownsampled.ToList();
        realtimeInfo.navigationPath = (Navigation.NavigationAgent.main != null && Navigation.NavigationAgent.main.state.path != null && Navigation.NavigationAgent.main.state.path.status == NavigationStatus.Navigating) ? Navigation.NavigationAgent.main.state.path.positions.ToList() : null;
         if(KinovaModule.main != null) {
            realtimeInfo.armJoints = KinovaModule.main.jointAngles.ToList();
            realtimeInfo.armPos = KinovaModule.main.tcpPos;
            realtimeInfo.armRot = KinovaModule.main.tcpRot;

        }
        if (UrModule.main != null) {
            realtimeInfo.armJoints = UrModule.main.jointAngles.ToList();
            realtimeInfo.armPos = UrModule.main.tcpPos;
            realtimeInfo.armRot = UrModule.main.tcpRot;

        }
    }
    public override MapMarker dockedMarker { get { return StartTruOS.main.GetDockedMarker(); } }
    //[LogParameter]
    //
    //public string laserpointsDS { get { return string.Join(",", realtimeInfo.laserPointsDownsampled.ToList()); } }

    public override IEnumerator RelativeMove(float relative, Mission context = null) {
        while (LocalizationModule.main.localizationState != LocalizationModule.LocalizationState.Localized) {
            yield return context.WaitForErrorResolve("Not localized!");
        }
        if (relative > 0) {
            yield return Navigation.NavigationAgent.main.MoveForward(relative, Navigation.NavigationAgent.main.settings.velocityMultiplyer);
        } else {
            yield return Navigation.NavigationAgent.main.MoveBackward(-relative, Navigation.NavigationAgent.main.settings.velocityMultiplyer);
        }
    }
    public override IEnumerator MoveTo(Vector2 position, float rotation, Mission context = null) {
        if (StartTruOS.main.parametersTruOS.isDocked && StartTruOS.main.parametersTruOS.dockedMarker.markerType != MapMarkerType.Rack) {
            yield return new UndockCommand().Execute(context);
        }

        while (LocalizationModule.main.localizationState != LocalizationModule.LocalizationState.Localized) {
            yield return context.WaitForErrorResolve("Not localized!");
        }
        //float velMultiplierBackup = Navigation.NavigationAgent.main.settings.velocityMultiplyer;
        var navHandle = Navigation.NavigationAgent.main.GoTo(new Vector2(position.x, position.y), (Vector2)(Quaternion.Euler(0, 0, rotation) * new Vector3(0, 1, 0)), true, true, context);

        while (!navHandle.done) {
            yield return new WaitForEndOfFrame();
        }
        //Navigation.NavigationAgent.main.SetMaxVelocityMultiplyer(velMultiplierBackup);
        yield return new WaitForEndOfFrame();
        yield return new WaitForEndOfFrame();
    }
    public override IEnumerator Docking(MapMarker marker, Mission context = null) {
        yield return Undocking(context);
        yield return MoveTo(new Vector2(marker.x, marker.y) + (Vector2)(Quaternion.Euler(0, 0, marker.r) * marker.entryPos), marker.r + (marker.isFrontMarker ? 180 : 0), context);

        switch (marker.markerType) {
            
            case MapMarkerType.L:
                break;
            case MapMarkerType.VL:
                break;
            case MapMarkerType.LVL:
            case MapMarkerType.Charger:
                yield return DockingManager.main.DockLVLMarker(marker, context);
                break;
            default:
                
                break;
        }

        StartTruOS.main.SetDockedMarker(marker);
    
    }
    public override IEnumerator Undocking(Mission context = null) {
        if (StartTruOS.main.parametersTruOS.isDocked) {
            
            yield return RelativeMove((StartTruOS.main.parametersTruOS.dockedMarker.isFrontMarker ? -1 : 1) * 0.8f, context);//StartTruOS.main.parametersTruOS.dockedMarker.entryPos.y
            StartTruOS.main.SetDockedMarker(null);
            AgvInterface.main.setSafetyState(SafetyState.Wide);
        }
    }
    public override IEnumerator SetFootprint(Rect footprint, Mission context = null) {
        FollowUnityPath.main.SetSizeFootPrint(new Vector4(0, (footprint.size.x - 0.8f) / 2, 0, (footprint.size.y - 0.6f) / 2), new Vector2(0.8f, 0.6f));
        yield return new WaitForSecondsRealtime(1);
    }
    public override IEnumerator SetSpeed(float speed, Mission context = null) {
        Navigation.NavigationAgent.main.SetMaxVelocityMultiplyer(Mathf.Clamp01(speed));
        yield return new WaitForEndOfFrame();
    }

    public override IEnumerator ChangeMap(Map map, Mission context = null) {
        yield return StartTruOS.main.LoadMap(map);
    }

    public override IEnumerator MoveOnPath(List<Vector2> pathPoints, bool backwards, float? finalRotation = null, Mission context = null) {
        while (LocalizationModule.main.localizationState != LocalizationModule.LocalizationState.Localized) {
            yield return context.WaitForErrorResolve("Not localized!");
        }
        var navigationHandle = Navigation.NavigationAgent.main.MoveOnPath(pathPoints, backwards, finalRotation, context);


        while (!navigationHandle.done) {
            yield return new WaitForEndOfFrame();
        }
    }

    public override void OnManualMove(ManualMoveCommand cmd)
    {
        AgvInterface.main.differentialDrive.SetTargetVelocity(cmd.velocity.x, cmd.velocity.y);
        safetyState = cmd.safety ? SafetyState.Wide : SafetyState.Narrow;
        AgvInterface.main.safetyState = safetyState;
        //if (FindObjectOfType<HookModule>() != null) {
        //    FindObjectOfType<HookModule>().SetHookNow(false);
        //}
        //AgvInterface.main.SetLifter(cmd.lifter);
    }
    public override void StopManualMove() {
        AgvInterface.main.differentialDrive.SetTargetVelocity(0,0);
    }

    public override void SetSeedPosition(Vector2 pos, float rot) {
        LocalizationModule.main.SetSeed(pos, rot);
    }

    public override IEnumerator TryDetectMarker(MapMarker marker, CoroutineReturnValue<bool> returnVal, Mission context = null) {
        System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < 3000) {
            switch (marker.markerType) {
                case MapMarkerType.Rack:
        yield return context.WaitForErrorResolve("Not Implemented");
                    break;
                case MapMarkerType.L:
        yield return context.WaitForErrorResolve("Not Implemented");
                    break;
                case MapMarkerType.VL:
        yield return context.WaitForErrorResolve("Not Implemented");
                    break;
                case MapMarkerType.LVL:
        yield return context.WaitForErrorResolve("Not Implemented");
                    break;
                case MapMarkerType.Charger:
        yield return context.WaitForErrorResolve("Not Implemented");
                    break;
                case MapMarkerType.Trailer:
                    Matrix4x4 searchPos = Matrix4x4.TRS(new Vector3(marker.x, 0, marker.y), Quaternion.Euler(0, -marker.r, 0), Vector3.one);
                    var points = AgvInterface.main.sensorFront.worldPoints.Concat(AgvInterface.main.sensorBack.worldPoints).Where(val => (val - searchPos.GetPosition().AsVector2()).magnitude < 0.7f).ToList();
                    if (DockingManager.main.newMarkerDetection.DetectMarker("trailer", points, searchPos, out _)) {
                        returnVal.value = true;
                        yield break;
                    }

                    break;
                default:
        yield return context.WaitForErrorResolve("Not Implemented");
                    break;
            }
            yield return null;
        }
        returnVal.value = false;

    }

#endif


}
