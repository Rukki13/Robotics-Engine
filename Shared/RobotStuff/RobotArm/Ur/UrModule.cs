using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

using UnityEngine.UI;

[Serializable]
public class UrRealtimeInfo : ModuleRealtimeInfo {
    [ModuleRealtimeLevel(ModuleRealtimeInfoLevel.Always)]
    public Vector3 position;
    [ModuleRealtimeLevel(ModuleRealtimeInfoLevel.Always)]
    public Quaternion rotation;
    [ModuleRealtimeLevel(ModuleRealtimeInfoLevel.Always)]
    public float[] jointAngles;
}




[ModuleName("UR", "#55A3D7")]
public class UrModule : Module<AgvModuleRealtimeInfo, ModuleRealtimeControllPlaceholder> {


#if ROBOT
    public UrController controller;
    public URDashboardConnector dashboard;
    public URRobotManager manager;
    public static UrModule main;
    public Vector3 tcpPos;
    public Vector3 tcpRot;
    public float[] jointAngles;

    public bool testProgram;
    public string testProgramName;
    

    IEnumerator DoTestProgram() {
        Debug.Log("Start play testprogram");
        yield return PlayProgram(testProgramName, new Mission());
        Debug.Log("End play testprogram");
    }
    private void Awake() {
        base.Awake();
        main = this;
        manualMoveStopwatch.Start();
    }

    protected void Update() {
        jointAngles = manager.urRobotState.JointsRad;
       


        tcpPos = manager.tcpPositionCoordinateSystem.localPosition;
        tcpRot = manager.tcpPositionCoordinateSystem.localRotation.eulerAngles;
        lock (manualMoveStopwatch) {
            if (manualMove && manualMoveStopwatch.ElapsedMilliseconds > 300) {
                manualMove = false;
                OnManualMove(new float[6]);
            }
        }

        if (testProgram) {
            testProgram = false;
            StartCoroutine(DoTestProgram());
        }

    }
   
    public IEnumerator SetGripper(float gripperState) {
        yield return controller.SetVaccuum(gripperState > 0.5f);
        yield return new WaitForSecondsRealtime(9);
    }

    public IEnumerator MoveTo(Vector3 position, Vector3 rotation, Mission context = null) {
        yield return controller.MoveTcpToPoint(new UrPathPoint(position, Quaternion.Euler(rotation)), CoordinateSpace.Local);
    }
    public IEnumerator PlayProgram(string programName, Mission context = null) {
        bool suc = false;
        yield return dashboard.RunURProgram(programName + ".urp", success => suc = success);
        if (!suc) {
            yield return context.WaitForErrorResolve($"Problem playing urprogram {programName}.urp");
        }
    }
    public IEnumerator MoveJoints(float[] target, float angleReached = 1, Mission context = null) {
        throw new NotImplementedException();
    }


    public void OnManualMove(float[] cmd) {
                throw new NotImplementedException();


    }


    public static System.Diagnostics.Stopwatch manualMoveStopwatch = new System.Diagnostics.Stopwatch();
    bool manualMove = false;
    public void ManualMove(float[] cmd) {
        lock (manualMoveStopwatch) {
            manualMoveStopwatch.Restart();
            manualMove = true;
            Debug.Log(string.Join(", ", cmd));
            OnManualMove(cmd);

        }
    }

    public override void OnStop() {
        //positionLocked = false;
        //controller.SetReferenceFrame("tool");
        dashboard.StopURProgram();
        StopAllCoroutines();
        //controller.SendTcpCommand(new float[6]);

    }

#endif

    #region commands 
    [CommandCathegory("UR")]
    [CommandName("Gripper")]
    public class GripperCommand : MissionCommand {
        [BlockParameter("state", BlockParameterType.Slider)]
        [SerializeParameter(0)]
        public float state;
        public GripperCommand() { }
        public GripperCommand(float state) {
            this.state = state;
        }

#if ROBOT
        protected override IEnumerator ExecuteSelf(Mission context) {
            yield return UrModule.main.SetGripper(state);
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








    [System.Serializable]
    [CommandCathegory("UR")]
    [CommandName("Move Arm To Position")]
    public class MoveToArmPositionCommand : MissionCommand {


        [BlockParameter("x", BlockParameterType.Float)]
        [SerializeParameter(0)]
        public float x;
        [BlockParameter("y", BlockParameterType.Float)]
        [SerializeParameter(1)]
        public float y;
        [BlockParameter("z", BlockParameterType.Float)]
        [SerializeParameter(2)]
        public float z;
        [BlockParameter("rx", BlockParameterType.Float)]
        [SerializeParameter(3)]
        public float rx;
        [BlockParameter("ry", BlockParameterType.Float)]
        [SerializeParameter(4)]
        public float ry;
        [BlockParameter("rz", BlockParameterType.Float)]
        [SerializeParameter(5)]
        public float rz;

        public MoveToArmPositionCommand() { }
        public MoveToArmPositionCommand(Vector3 translation, Vector3 rotation) {
            x = translation.x; y = translation.y; z = translation.z;
            rx = rotation.x; ry = rotation.y; rz = rotation.z;
        }

#if ROBOT
        protected override IEnumerator ExecuteSelf(Mission context) {

            //var navHandle = Navigation.NavigationAgent.main.GoTo(new Vector2(translationX, translationY), (Vector2)(Quaternion.Euler(0, 0, rotation) * new Vector3(0, 1, 0)), true);
            //
            //while (!navHandle.done) {
            //    yield return new WaitForEndOfFrame();
            //}
            ////Navigation.NavigationAgent.main.SetMaxVelocityMultiplyer(velMultiplierBackup);
            //yield return new WaitForEndOfFrame();
            yield return UrModule.main.MoveTo(new Vector3(x, y, z), new Vector3(rx, ry, rz));

        }
#endif

        protected override void SerializeContent(JsonTextWriter writer) {
        }


        protected override void DeserializeContent(JsonReader reader) {
        }

#if UI
        public override void Decompile() {
            var button = uiBlock.AddButton("SetCurrent");
            button.onClick.AddListener(OnClick);
            base.Decompile();
            uiBlock.blockName.text = "Move to";
            
        }

        void OnClick() {
            
            Debug.Log("Clicked");
            SetPosition();
        }

        void SetPosition() {
            var current = FindObjectsOfType<AgvPreview>().First(val => val.realtimeInfo.state != AgvState.Offline && val.realtimeInfo.modules.Contains("UR"));

            var pos = current.realtimeInfo.armPos;
            var rot = current.realtimeInfo.armRot;
            uiBlock.FindFloatField("x").text = pos.x.ToString();
            uiBlock.FindFloatField("y").text =  pos.y.ToString();
            uiBlock.FindFloatField("z").text = pos.z.ToString();
            uiBlock.FindFloatField("rx").text = rot.x.ToString();
            uiBlock.FindFloatField("ry").text = rot.y.ToString();
            uiBlock.FindFloatField("rz").text = rot.z.ToString();


        }
#endif

    }

    [System.Serializable]
    [CommandCathegory("UR")]
    [CommandName("Move Arm To Joints")]
    public class MoveToArmJointCommand : MissionCommand {


        [BlockParameter("j1", BlockParameterType.Float)]
        [SerializeParameter(0)]
        public float j1;
        [BlockParameter("j2", BlockParameterType.Float)]
        [SerializeParameter(1)]
        public float j2;
        [BlockParameter("j3", BlockParameterType.Float)]
        [SerializeParameter(2)]
        public float j3;
        [BlockParameter("j4", BlockParameterType.Float)]
        [SerializeParameter(3)]
        public float j4;
        [BlockParameter("j5", BlockParameterType.Float)]
        [SerializeParameter(4)]
        public float j5;
        [BlockParameter("j6", BlockParameterType.Float)]
        [SerializeParameter(5)]
        public float j6;
        public MoveToArmJointCommand() { }


#if ROBOT
        protected override IEnumerator ExecuteSelf(Mission context) {

            //var navHandle = Navigation.NavigationAgent.main.GoTo(new Vector2(translationX, translationY), (Vector2)(Quaternion.Euler(0, 0, rotation) * new Vector3(0, 1, 0)), true);
            //
            //while (!navHandle.done) {
            //    yield return new WaitForEndOfFrame();
            //}
            ////Navigation.NavigationAgent.main.SetMaxVelocityMultiplyer(velMultiplierBackup);
            //yield return new WaitForEndOfFrame();
            yield return UrModule.main.MoveJoints(new float[] { j1, j2, j3, j4, j5, j6 });

        }
#endif

        protected override void SerializeContent(JsonTextWriter writer) {
        }


        protected override void DeserializeContent(JsonReader reader) {
        }

#if UI
        public override void Decompile() {
            var button = uiBlock.AddButton("SetCurrent");
            button.onClick.AddListener(OnClick);
            base.Decompile();
            uiBlock.blockName.text = "Move to";
            
        }

        void OnClick() {

            Debug.Log("Clicked");
            SetPosition();
        }

        void SetPosition() {
            var current = FindObjectsOfType<AgvPreview>().First(val => val.realtimeInfo.state != AgvState.Offline && val.realtimeInfo.modules.Contains("UR")).realtimeInfo.armJoints;

            uiBlock.FindFloatField("j1").text = current[0].ToString();
            uiBlock.FindFloatField("j2").text = current[1].ToString();
            uiBlock.FindFloatField("j3").text = current[2].ToString();
            uiBlock.FindFloatField("j4").text = current[3].ToString();
            uiBlock.FindFloatField("j5").text = current[4].ToString();
            uiBlock.FindFloatField("j6").text = current[5].ToString();


        }
#endif

    }

    [CommandCathegory("UR")]
    [CommandName("UR Program")]
    public class ExecuteUrProgram : MissionCommand {
        [BlockParameter("name", BlockParameterType.Text)]
        [SerializeParameter(0)]
        public string programName;
        public ExecuteUrProgram() { }
        public ExecuteUrProgram(string programName) {
            this.programName = programName;
        }

#if ROBOT
        protected override IEnumerator ExecuteSelf(Mission context) {
            yield return FindObjectOfType<UrModule>(false).PlayProgram(programName, context);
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
