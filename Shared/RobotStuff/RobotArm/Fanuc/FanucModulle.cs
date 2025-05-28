using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

[Serializable]
public class FanucRealtimeInfo : ModuleRealtimeInfo {
    [ModuleRealtimeLevel(ModuleRealtimeInfoLevel.Always)]
    public Vector3 position;
    [ModuleRealtimeLevel(ModuleRealtimeInfoLevel.Always)]
    public Quaternion rotation;
    [ModuleRealtimeLevel(ModuleRealtimeInfoLevel.Always)]
    public float[] jointAngles;
}


public class FanucRealtimeControll : ModuleRealtimeControll {
    public Vector2 velocity;
}


[ModuleName("Fanuc", "#FED100")]
public class FanucModulle : Module<FanucRealtimeInfo, FanucRealtimeControll> {


//#if ROBOT
//
//    public FanucTest fanucController;
//    public static FanucModulle main;
//    public Vector3 tcpPos;
//    public Vector3 tcpRot;
//    public float[] jointAngles;
//    private void Awake() {
//        base.Awake();
//        main = this;
//        manualMoveStopwatch.Start();
//    }
//
//    protected void Update() {
//
//        
//        tcpPos = fanucController.tcp.position;
//        tcpRot = fanucController.tcp.rotation.eulerAngles;
//        jointAngles = fanucController.joints.Select(val => (float)val).ToArray();
//    }
//    public IEnumerator SetGripper(float gripperState) {
//        //controller.SetGripper(Mathf.RoundToInt(Mathf.Clamp01(gripperState) * 100));
//        //yield return new WaitForSecondsRealtime(1);
//        //yield return fanucController.gri(programName);
//        yield return null;
//    }
//
//
//    public IEnumerator PlayProgram(string programName, Mission context) {
//        fanucController.ResetError();
//        yield return fanucController.CallProgram(programName);
//    }
//    //public void OnManualMove(float[] cmd) {
//    //    Debug.Log("Kinova On Manual move " + cmd.Length);
//    //    float tcpMaxForce = 40;
//    //    for (int i = 0; i < 3; i++) {
//    //        if (cmd[i] > 0) {
//    //            cmd[i] *= Mathf.Clamp((tcpMaxForce - controller.CurrentTcpForce[i]) / tcpMaxForce, 0, 1);
//    //        } else {
//    //            cmd[i] *= -Mathf.Clamp((-tcpMaxForce - controller.CurrentTcpForce[i]) / tcpMaxForce, -1, 0);
//    //        }
//    //    }
//    //    //cmd[2] = Mathf.Clamp(cmd[2], Mathf.Min(0, -tcpMaxForce - controller.CurrentTcpForce[2])/ tcpMaxForce, Mathf.Max(0, tcpMaxForce - controller.CurrentTcpForce[2]) / tcpMaxForce);
//    //
//    //    if (cmd.Length == 6) {
//    //        controller.SendTcpCommand(cmd);
//    //    } else if (cmd.Length == 7) {
//    //        controller.SendJointCommand(cmd);
//    //    }
//    //
//    //}
//
//
//    public static System.Diagnostics.Stopwatch manualMoveStopwatch = new System.Diagnostics.Stopwatch();
//    bool manualMove = false;
//    public void ManualMove(float[] cmd) {
//        lock (manualMoveStopwatch) {
//            manualMoveStopwatch.Restart();
//            manualMove = true;
//            Debug.Log(string.Join(", ", cmd));
//            //OnManualMove(cmd);
//
//        }
//    }
//
//    public override void OnStop() {
//        StopAllCoroutines();
//        fanucController.StopProgram();
//
//    }
//
//#endif
//
//    #region commands 
//    [CommandCathegory("Fanuc")]
//    [CommandName("Gripper")]
//    public class FanucGripperCommand : MissionCommand {
//        [BlockParameter("state", BlockParameterType.Slider)]
//        [SerializeParameter(0)]
//        public float state;
//        public FanucGripperCommand() { }
//        public FanucGripperCommand(float state) {
//            this.state = state;
//        }
//
//#if ROBOT
//        protected override IEnumerator ExecuteSelf(Mission context) {
//            yield return FanucModulle.main.SetGripper(state);
//        }
//#endif
//
//        protected override void SerializeContent(JsonTextWriter writer) {
//
//        }
//
//
//        protected override void DeserializeContent(JsonReader reader) {
//
//        }
//#if UI
//
//        public override void Compile() {
//            base.Compile();
//        }
//
//        public override void Decompile() {
//            base.Decompile();
//        }
//#endif
//    }
//
//
//    [CommandCathegory("Fanuc")]
//    [CommandName("Fanuc Program")]
//    public class FanucProgramCommand : MissionCommand {
//        [BlockParameter("name", BlockParameterType.Text)]
//        [SerializeParameter(0)]
//        public string programName;
//        public FanucProgramCommand() { }
//        public FanucProgramCommand(string programName) {
//            this.programName = programName;
//        }
//
//#if ROBOT
//        protected override IEnumerator ExecuteSelf(Mission context) {
//            yield return FanucModulle.main.PlayProgram(programName, context);
//        }
//#endif
//
//        protected override void SerializeContent(JsonTextWriter writer) {
//
//        }
//
//
//        protected override void DeserializeContent(JsonReader reader) {
//
//        }
//#if UI
//
//        public override void Compile() {
//            base.Compile();
//        }
//
//        public override void Decompile() {
//            base.Decompile();
//        }
//#endif
//    }
//
//
//    #endregion
}
