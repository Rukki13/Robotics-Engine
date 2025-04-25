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
public class KinovaRealtimeInfo : ModuleRealtimeInfo {
    [ModuleRealtimeLevel(ModuleRealtimeInfoLevel.Always)]
    public Vector3 position;
    [ModuleRealtimeLevel(ModuleRealtimeInfoLevel.Always)]
    public Quaternion rotation;
    [ModuleRealtimeLevel(ModuleRealtimeInfoLevel.Always)]
    public float[] jointAngles;
}


public class KinovaControll : ModuleRealtimeControll {
    public Vector2 velocity;
}


[ModuleName("Kinova", "#011A72")]
public  class KinovaModule : Module<AgvModuleRealtimeInfo, ModuleRealtimeControllPlaceholder> {


#if ROBOT
    public TruRobotCommand.RobotCommandControllerKinova controller;
    public static KinovaModule main;
    public Vector3 tcpPos;
    public Vector3 tcpRot;
    public float[] jointAngles;
    public bool positionLocked = false;
    public Vector3 lockPosition;
    Coroutine lockPosCoroutine;
    [SerializeField]
    private float[] lastJoints;
    [SerializeField]
    private int[] jointRotations = new int[7];
    private void Awake() {
        base.Awake();
        main = this;
        manualMoveStopwatch.Start();
    }
    
    protected void Update() {

        var newJoints = controller.CurrentJoints.ToArray();
        for (int i = 0; i < newJoints.Length; i++) {
            if (lastJoints[i] == 0) {
                jointAngles[i] = newJoints[i];
                lastJoints[i] = newJoints[i];
            }
        }
       
        for (int i = 0; i < newJoints.Length; i++) {
            if (lastJoints[i] < 10 && newJoints[i] > 350) {
                Debug.Log("asdfasdf " + i + " " + lastJoints[i] + " " + newJoints[i]);
                jointRotations[i]--;
            }
            if (lastJoints[i] > 350 && newJoints[i] < 10) {
                jointRotations[i]++;
            }
            jointAngles[i] = newJoints[i] + 360 * jointRotations[i];
        }
        lastJoints = newJoints;


        tcpPos = new Vector3(controller.CurrentTcp[0], controller.CurrentTcp[1], controller.CurrentTcp[2]);
        tcpRot = new Vector3(controller.CurrentTcp[3], controller.CurrentTcp[4], controller.CurrentTcp[5]);
        lock (manualMoveStopwatch) {
            if (manualMove && manualMoveStopwatch.ElapsedMilliseconds > 300) {
                manualMove = false;
                OnManualMove(new float[6]);
            }
        }
        if (positionLocked) {
            Debug.DrawLine(Vector3.zero, lockPosition);
        }
       
    }
    public Vector3 DEBUG_Target;
    public float compensationSpeed = 1;
    public float compensationVelocitySpeed = 1;
    
    private IEnumerator PositionLockUpdate() {
        controller.SetReferenceFrame("base");
        System.Diagnostics.Stopwatch sw = new System.Diagnostics.Stopwatch();
        Vector3 lastLocalLockPos = Vector3.zero;
        while (positionLocked) {
            var localLockPos = transform.worldToLocalMatrix.MultiplyPoint(lockPosition);
            DEBUG_Target = new Vector3(localLockPos.z, -localLockPos.x, localLockPos.y);
            Vector3 positionCompensationSpleed = compensationSpeed * (localLockPos - new Vector3(-controller.CurrentTcp[1], controller.CurrentTcp[2], controller.CurrentTcp[0]));
            Vector3 velCompensation = (localLockPos - lastLocalLockPos) * sw.ElapsedMilliseconds * 0.001f * compensationVelocitySpeed;
            lastLocalLockPos = localLockPos;

            sw.Restart();
            //compensationSpeed * (localLockPos.z - controller.CurrentTcp[0]), 
            //    compensationSpeed * (-localLockPos.x - controller.CurrentTcp[1]), 
            //    compensationSpeed * (localLockPos.y - controller.CurrentTcp[2])


            Vector3 compSpeed = positionCompensationSpleed + velCompensation;
            //controller.SetTCP(new float[] { localLockPos.z, -localLockPos.x, localLockPos.y, controller.CurrentTcp[3], controller.CurrentTcp[4], controller.CurrentTcp[5] });
            controller.SendTcpCommand(new float[] { compSpeed.z, -compSpeed.x, compSpeed.y, 0, 0, 0 });
            yield return new WaitForSecondsRealtime(1/30.0f);
        }
    }
    public IEnumerator SetGripper(float gripperState) {
        controller.SetGripper(Mathf.RoundToInt(Mathf.Clamp01(gripperState) * 100));
        yield return new WaitForSecondsRealtime(1);
    }
    public IEnumerator LockPosition() {
        if(lockPosCoroutine != null) {
            StopCoroutine(lockPosCoroutine);
        }
        positionLocked = true;
        lockPosition = transform.localToWorldMatrix.MultiplyPoint(new Vector3(-controller.CurrentTcp[1], controller.CurrentTcp[2], controller.CurrentTcp[0]));
        lockPosCoroutine = StartCoroutine(PositionLockUpdate());
        yield return null;
    }
    public IEnumerator UnLockPosition() {
        positionLocked = false;
        if (lockPosCoroutine != null) {
            StopCoroutine(lockPosCoroutine);
            lockPosCoroutine = null;
        }
        StopAllCoroutines();
        controller.SendTcpCommand(new float[6]);
        yield return new WaitForEndOfFrame();
        controller.SetReferenceFrame("tool");
        yield return new WaitForEndOfFrame();
        controller.SendTcpCommand(new float[6]);
        yield return new WaitForEndOfFrame();

    }

    public  IEnumerator MoveTo(Vector3 position, Vector3 rotation, Mission context = null) {
      
        var target = new float[] { position.x, position.y, position.z, rotation.x, rotation.y, rotation.z };
        controller.SetTCP(target);

        
        while (true) {
            yield return new WaitForEndOfFrame();
            try {
                bool reached = true;
                for (int i = 0; i < 3; i++) {
                    reached &= Mathf.Abs(target[i] - controller.CurrentTcp[i]) < 0.01f;
                }
                //for (int i = 3; i < 6; i++) {
                //    reached &= Mathf.Abs(target[i] - controller.CurrentTcp[i]) < 1f;
                //}
        //r = new Vector3(-r.z, r.x, -r.y);

                var q1 = Quaternion.Euler(target[4], -target[5], -target[3]);
                var q2 = Quaternion.Euler(controller.CurrentTcp[4], -controller.CurrentTcp[5], -controller.CurrentTcp[3]);
                var angle = Quaternion.Angle(q1, q2);
                reached &= angle < 1;
                if (reached) {
                    break;
                }
            } catch (Exception e) {
                Debug.LogException(e);
            }
        }

    }

    public IEnumerator MoveJoints(float[] target, float angleReached = 1, Mission context = null) {
        float maxrange = target.Select((val, index) => Mathf.Abs(val - jointAngles[index])).Max();
        if (maxrange + 5 > 180) {
            int steps = Mathf.CeilToInt((maxrange + 5) / 180) + 1;

            float[] targetJoints = new float[7];
            float[] startJoints = jointAngles.ToArray();
            for (int i = 0; i < steps; i++) {
                for (int j = 0; j < 7; j++) {
                    targetJoints[j] = (Mathf.Lerp(startJoints[j], target[j], (i + 1.0f) / steps));// ( % 360 + 360) % 360;
                }
                float[] targetJointsRectified = targetJoints.ToArray();
                for (int j = 0; j < 7; j++) {
                    targetJointsRectified[j] = (targetJointsRectified[j] % 360 + 360) % 360;
                }
                controller.SetJoints(targetJointsRectified);
                while (true) {
                    yield return new WaitForEndOfFrame();
                    try {
                        bool reached = true;

                        for (int k = 0; k < 7; k++) {
                            reached &= Mathf.Abs(targetJoints[k] - jointAngles[k]) < angleReached;
                        }
                        if (reached) {
                            break;
                        }
                    } catch (Exception e) {
                        Debug.LogException(e);
                    }
                }
            }
        } else {
            float[] targetJointsRectified = target.ToArray();
            for (int j = 0; j < 7; j++) {
                targetJointsRectified[j] = (targetJointsRectified[j] % 360 + 360) % 360;
            }
            controller.SetJoints(targetJointsRectified);
            while (true) {
                yield return new WaitForEndOfFrame();
                try {
                    bool reached = true;

                    for (int i = 0; i < 7; i++) {
                        reached &= Mathf.Abs(target[i] - jointAngles[i]) < angleReached;
                    }
                    if (reached) {
                        break;
                    }
                } catch (Exception e) {
                    Debug.LogException(e);
                }

            }
        }
    }
   

    public void OnManualMove(float[] cmd) {
        Debug.Log("Kinova On Manual move " + cmd.Length);
        float tcpMaxForce = 40;
        for (int i = 0; i < 3; i++) {
            if (cmd[i] > 0) {
                cmd[i] *= Mathf.Clamp((tcpMaxForce - controller.CurrentTcpForce[i]) / tcpMaxForce, 0, 1);
            } else {
                cmd[i] *= -Mathf.Clamp((-tcpMaxForce - controller.CurrentTcpForce[i]) / tcpMaxForce, -1, 0);
            }
        }
        //cmd[2] = Mathf.Clamp(cmd[2], Mathf.Min(0, -tcpMaxForce - controller.CurrentTcpForce[2])/ tcpMaxForce, Mathf.Max(0, tcpMaxForce - controller.CurrentTcpForce[2]) / tcpMaxForce);
       
        if (cmd.Length == 6) {
            controller.SendTcpCommand(cmd);
        }else if (cmd.Length == 7) {
            controller.SendJointCommand(cmd);
        }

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
        positionLocked = false;
        controller.SetReferenceFrame("tool");

        StopAllCoroutines();
        controller.SendTcpCommand(new float[7]);

    }

#endif

    #region commands 
    [CommandCathegory("Kinova")]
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
            yield return KinovaModule.main.SetGripper(state);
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



    [CommandCathegory("Kinova")]
    [CommandName("Lock Position")]
    public class LockPostionCommand : MissionCommand {
        [BlockParameter("lock", BlockParameterType.Toggle)]
        [SerializeParameter(0)]
        public bool doLock;
        public LockPostionCommand() { }
        public LockPostionCommand(bool doLock) {
            this.doLock = doLock;
        }

#if ROBOT
        protected override IEnumerator ExecuteSelf(Mission context) {
            if (doLock) {
                yield return KinovaModule.main.LockPosition();
            } else {
                yield return KinovaModule.main.UnLockPosition();
            }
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





    [CommandCathegory("Kinova")]
    [CommandName("Relative Move")]
    public class KinovaRelativeMoveCommand : MissionCommand {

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

        public KinovaRelativeMoveCommand() { }
        public KinovaRelativeMoveCommand(Vector3 translation, Vector3 rotation) {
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
            yield return KinovaModule.main.MoveTo(new Vector3(x, y, z) + KinovaModule.main.tcpPos, new Vector3(rx, ry, rz) + KinovaModule.main.tcpRot);

        }
#endif

        protected override void SerializeContent(JsonTextWriter writer) {
        }


        protected override void DeserializeContent(JsonReader reader) {
        }

#if UI
        Button recordButton;
        public override void Decompile() {
            recordButton = uiBlock.AddButton("StartRecord");
            recordButton.onClick.AddListener(OnClick);
            base.Decompile();
            uiBlock.blockName.text = "Move to";
           
        }
        bool recording = false;
        void OnClick() {
            Debug.Log("Clicked");
            if (recording) {
                recordButton.GetComponentInChildren<TMPro.TMP_Text>().text = "StartRecord";
            } else {
                recordButton.GetComponentInChildren<TMPro.TMP_Text>().text = "StopRecord";
            }
            SetPosition();
            recording = !recording;
        }
        float[] savedstate;
        void SetPosition() {
            var current = FindObjectsOfType<AgvPreview>().First(val => val.realtimeInfo.state != AgvState.Offline && val.realtimeInfo.modules.Contains("Kinova"));
            var pos = current.realtimeInfo.armPos;
            var rot = current.realtimeInfo.armRot;
            float[] currentp = new float[] { pos.x, pos.y, pos.z, rot.x, rot.y, rot.z};
            if (recording) {
                for (int i = 0; i < 6; i++) {
                    currentp[i] = currentp[i] - savedstate[i];
                }
                uiBlock.FindFloatField("x").text =  currentp[0] .ToString();
                uiBlock.FindFloatField("y").text =  currentp[1] .ToString();
                uiBlock.FindFloatField("z").text =  currentp[2] .ToString();
                uiBlock.FindFloatField("rx").text = currentp[3] .ToString();
                uiBlock.FindFloatField("ry").text = currentp[4] .ToString();
                uiBlock.FindFloatField("rz").text = currentp[5].ToString();
            } else {
                savedstate = currentp;
            }
            
            


        }
#endif
    }


    [CommandCathegory("Kinova")]
    [CommandName("Path")]
    public class KinovaRecordPathCommand : MissionCommand {

        [SerializeParameter(0)]
        public string path;
       

        public KinovaRecordPathCommand() { }
      

#if ROBOT
        protected override IEnumerator ExecuteSelf(Mission context) {

            string[] lines = path.Split("\n");
            for (int i = 0; i < lines.Length; i++) {
                string line = lines[i];
                float[] floats = line.Split("|").Select(val => float.Parse(val)).ToArray();
                yield return KinovaModule.main.MoveJoints(floats, 5);
            }
        }
#endif

        protected override void SerializeContent(JsonTextWriter writer) {
        }


        protected override void DeserializeContent(JsonReader reader) {
        }

#if UI
        Button recordButton;
        public override void Decompile() {
            recordButton = uiBlock.AddButton("StartRecord");
            recordButton.onClick.AddListener(OnClick);
            base.Decompile();
            uiBlock.blockName.text = "Path";
           
        }
        bool recording = false;
        void OnClick() {
            Debug.Log("Clicked");
            recording = !recording;
            if (recording) {
                recordButton.GetComponentInChildren<TMPro.TMP_Text>().text = "StopRecord";
                uiBlock.StartCoroutine(SetPosition());
            } else {
                recordButton.GetComponentInChildren<TMPro.TMP_Text>().text = "StartRecord";
                
            }

           
        }


        IEnumerator SetPosition() {
            var current = FindObjectsOfType<AgvPreview>().First(val => val.realtimeInfo.state != AgvState.Offline && val.realtimeInfo.modules.Contains("Kinova"));

            List<string> positions = new List<string>();

            var lastPos = Vector3.one * 100000;
            var lastRot = Vector3.one * 100000;
            while (recording) {

                var pos = current.realtimeInfo.armPos;
                var rot = current.realtimeInfo.armRot;

                if ((pos-lastPos).magnitude > 0.01f || (rot - lastRot).magnitude > 5f) {

                    positions.Add(string.Join("|", current.realtimeInfo.armJoints));
                    lastPos = pos;
                    lastRot = rot;
                    Debug.Log("Add pos");
                }
                yield return new WaitForEndOfFrame();
            }
            positions.Add(string.Join("|", current.realtimeInfo.armJoints));



            path = string.Join("\n", positions);



            yield return null;
           
        }
#endif
    }


    [System.Serializable]
    [CommandCathegory("Kinova")]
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
            yield return KinovaModule.main.MoveTo(new Vector3(x, y, z), new Vector3(rx, ry, rz));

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
            var current = FindObjectsOfType<AgvPreview>().First(val => val.realtimeInfo.state != AgvState.Offline && val.realtimeInfo.modules.Contains("Kinova"));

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
    [CommandCathegory("Kinova")]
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
        [BlockParameter("j7", BlockParameterType.Float)]
        [SerializeParameter(6)]
        public float j7;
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
            yield return KinovaModule.main.MoveJoints(new float[] {j1,j2,j3,j4,j5, j6, j7 });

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
            var current = FindObjectsOfType<AgvPreview>().First(val => val.realtimeInfo.state != AgvState.Offline && val.realtimeInfo.modules.Contains("Kinova")).realtimeInfo.armJoints;

            uiBlock.FindFloatField("j1").text = current[0].ToString();
            uiBlock.FindFloatField("j2").text = current[1].ToString();
            uiBlock.FindFloatField("j3").text = current[2].ToString();
            uiBlock.FindFloatField("j4").text = current[3].ToString();
            uiBlock.FindFloatField("j5").text = current[4].ToString();
            uiBlock.FindFloatField("j6").text = current[5].ToString();
            uiBlock.FindFloatField("j7").text = current[6].ToString();


        }
#endif

    }

    #endregion
}
