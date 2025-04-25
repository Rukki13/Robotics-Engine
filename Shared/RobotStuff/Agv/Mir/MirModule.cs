using Newtonsoft.Json;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
#if ROBOT
using TruMirManager;
#endif

[ModuleName("Mir", "#587ebf")]
public class MirModule : AgvModule {


#if ROBOT

    public Battery battery;
    [ModuleInitializationOrder(100)]
    public override void Initialize() {

    }

    public override void OnStop() {
        base.OnStop();
        MIRManager.main.PauseRobot();
        MIRManager.main.ClearMissions();
    }

    protected void Update() {
        base.Update();
        realtimeInfo.batteryPercentage = battery.batteryPercentage;
        realtimeInfo.position = new Vector2(MIRMainController.main.mirStatusData.position.x, MIRMainController.main.mirStatusData.position.y);
        realtimeInfo.rotation = MIRMainController.main.mirStatusData.position.orientation - 90;
        
        //realtimeInfo.batteryPercentage = battery.batteryPercentage;
        //realtimeInfo.position = Navigation.NavigationAgent.main.state.position;
        //realtimeInfo.rotation = Vector2.SignedAngle(new Vector2(0, 1), Navigation.NavigationAgent.main.state.forward);
        //realtimeInfo.charging = battery.isCharging;
        //realtimeInfo.laserPointsDownsampled = Navigation.NavigationAgent.main.state.localLaserPointsDownsampled.ToList();
        //realtimeInfo.navigationPath = (Navigation.NavigationAgent.main != null && Navigation.NavigationAgent.main.state.path != null && Navigation.NavigationAgent.main.state.path.status == NavigationStatus.Navigating) ? Navigation.NavigationAgent.main.state.path.positions.ToList() : null;
    }
    public override MapMarker dockedMarker { get { return StartTruOS.main.GetDockedMarker(); } }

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
        //yield return Undocking(context);
        //yield return MoveTo(new Vector2(marker.x, marker.y) + (Vector2)(Quaternion.Euler(0, 0, marker.r) * marker.entryPos), marker.r, context);
        //
        //switch (marker.markerType) {
        //
        //    case MapMarkerType.L:
        //        break;
        //    case MapMarkerType.VL:
        //        break;
        //    case MapMarkerType.LVL:
        //    case MapMarkerType.Charger:
        //        yield return DockingManager.main.DockLVLMarker(new Vector2(marker.x, marker.y), marker.isFrontMarker, marker.offsetTranslation, context);
        //        break;
        //    default:
        //
        //        break;
        //}

        //StartTruOS.main.SetDockedMarker(marker);
        MIRManager.main.UpdateDockingMission(marker.guid);
        
        yield return MIRManager.main.RunMissionAsync();
    }
    public override IEnumerator Undocking(Mission context = null) {
        if (StartTruOS.main.parametersTruOS.isDocked) {
            yield return RelativeMove((StartTruOS.main.parametersTruOS.dockedMarker.isFrontMarker ? -1 : 1) * StartTruOS.main.parametersTruOS.dockedMarker.entryPos.y, context);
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

    public override IEnumerator MoveOnPath(List<Vector2> pathPoints, bool backwards, float? finalRotation = 0, Mission context = null) {
        while (LocalizationModule.main.localizationState != LocalizationModule.LocalizationState.Localized) {
            yield return context.WaitForErrorResolve("Not localized!");
        }
        var navigationHandle = Navigation.NavigationAgent.main.MoveOnPath(pathPoints, backwards, finalRotation, context);


        while (!navigationHandle.done) {
            yield return new WaitForEndOfFrame();
        }
    }
    public IEnumerator ExecuteProgram(string missionName, Mission context = null) {
        var missionGuid = MIRMainController.main.GetGuidMission(MIRManager.main.url, missionName);
        if(missionGuid != "") {
            yield return MIRManager.main.RunMissionAsync(missionGuid);
        } else {
            yield return context.WaitForErrorResolve($"Mir has no mission with name '{missionName}'");
        }
    }

    public override void OnManualMove(ManualMoveCommand cmd) {
        AgvInterface.main.differentialDrive.SetTargetVelocity(cmd.velocity.x, cmd.velocity.y);
        safetyState = cmd.safety ? SafetyState.Wide : SafetyState.Narrow;
        AgvInterface.main.safetyState = safetyState;
        //AgvInterface.main.SetLifter(cmd.lifter);
    }
    public override void StopManualMove() {
        AgvInterface.main.differentialDrive.SetTargetVelocity(0,0);

    }
    public override void SetSeedPosition(Vector2 pos, float rot) {
        LocalizationModule.main.SetSeed(pos, rot);
    }





#endif


    #region commands 


    [CommandCathegory("Mir")]
    [CommandName("Mir Program")]
    public class ExecuteInnokProgram : MissionCommand {
        [BlockParameter("name", BlockParameterType.Text)]
        [SerializeParameter(0)]
        public string programName;
        public ExecuteInnokProgram() { }
        public ExecuteInnokProgram(string programName) {
            this.programName = programName;
        }

#if ROBOT
        protected override IEnumerator ExecuteSelf(Mission context) {
            yield return FindObjectOfType<MirModule>(false).ExecuteProgram(programName, context);
        }
#endif

        protected override void SerializeContent(JsonTextWriter writer) {

        }


        protected override void DeserializeContent(JsonReader reader) {

        }
#if UI

        public override void Compile() {
            base.Compile();
        }

        public override void Decompile() {
            base.Decompile();
        }
#endif
    }
    #endregion


}
