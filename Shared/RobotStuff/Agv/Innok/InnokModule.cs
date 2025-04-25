using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using UnityEngine.Networking;

[ModuleName("Innok", "#0000C8")]
public class InnokModule : AgvModule {

#if ROBOT
    [ModuleInitializationOrder(100)]
    public override void Initialize() {
        
    }

    protected void Update() {
        base.Update();
        realtimeInfo.batteryPercentage = Mathf.RoundToInt(InnokManager.main.currentBattery);
        realtimeInfo.position = InnokManager.main.position;
        realtimeInfo.rotation = -90 -InnokManager.main.rotation;
    }
    public override MapMarker dockedMarker { get { return StartTruOS.main.GetDockedMarker(); } }
    public  IEnumerator ExecuteProgram(string programName, Mission context = null) {
        DateTime dt = DateTime.Now;
        while (true) {
            try {
                InnokManager.main.StartMission(programName);
                break;
            } catch (Exception e) {
                Debug.LogException(e);
                Thread.Sleep(1000);
            }
        }

        yield return new WaitForSeconds(5);
        while (InnokManager.main.lastSetCurrentMissionRunning < dt) {
            yield return new WaitForSeconds(1);
        }
        while (InnokManager.main.currentMissionRunning != "") {
            yield return new WaitForSeconds(1);
        }
    }

    public override IEnumerator RelativeMove(float relative, Mission context = null) {
        yield return context.WaitForErrorResolve("Not Implemented!");
    }
    public override IEnumerator MoveTo(Vector2 position, float rotation, Mission context = null) {
        yield return context.WaitForErrorResolve("Not Implemented!");
    }
    public override IEnumerator Docking(MapMarker marker, Mission context = null) {
        yield return context.WaitForErrorResolve("Not Implemented!");

    }
    public override IEnumerator Undocking(Mission context = null) {
        yield return context.WaitForErrorResolve("Not Implemented!");

    }
    public override IEnumerator SetFootprint(Rect footprint, Mission context = null) {
        yield return context.WaitForErrorResolve("Not Implemented!");

    }
    public override IEnumerator SetSpeed(float speed, Mission context = null) {
        yield return context.WaitForErrorResolve("Not Implemented!");

    }

    public override IEnumerator ChangeMap(Map map, Mission context = null) {
        yield return StartTruOS.main.LoadMap(map);
    }

    public override IEnumerator MoveOnPath(List<Vector2> pathPoints, bool backwards, float? finalRotation = 0, Mission context = null) {
        yield return context.WaitForErrorResolve("Not Implemented!");

    }

    public override void OnManualMove(ManualMoveCommand cmd)
    {
        throw new System.NotImplementedException();
    }
    public override void StopManualMove() {
        throw new System.NotImplementedException();
    }
    public override void SetSeedPosition(Vector2 pos, float rot) {
        throw new System.NotImplementedException();
    }
    public override void OnStop() {
        base.OnStop();
        InnokManager.main.StopMission();
    }



#endif

    #region commands 


    [CommandCathegory("Innok")]
    [CommandName("Innok Program")]
    public class ExecuteInnokProgram : MissionCommand
    {
        [BlockParameter("name", BlockParameterType.Text)]
        [SerializeParameter(0)]
        public string programName;
        public ExecuteInnokProgram() { }
        public ExecuteInnokProgram(string programName)
        {
            this.programName = programName;
        }

#if ROBOT
        protected override IEnumerator ExecuteSelf(Mission context)
        {
            yield return FindObjectOfType<InnokModule>(false).ExecuteProgram(programName, context);
        }
#endif

        protected override void SerializeContent(JsonTextWriter writer)
        {

        }


        protected override void DeserializeContent(JsonReader reader)
        {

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
