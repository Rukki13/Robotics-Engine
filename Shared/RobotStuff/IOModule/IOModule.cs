using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using TMPro;
using System.Linq;
using System.Reflection;
[Serializable]
public class IORealtimeInfo : ModuleRealtimeInfo {
    public bool[] inputs;
    public bool[] outputs;
}
[Serializable]
public class IORealtimeControll : ModuleRealtimeControll {
    public List<int> addresses = new List<int>();
    public List<bool> values = new List<bool>();
}

[ModuleName("IO", "#949494")]
public  class IOModule : Module<IORealtimeInfo, IORealtimeControll> {
#if ROBOT
    public static IOModule main;
    public IOPinInterface ios;
    [LogParameter]
    public bool[] debugInPins;
    [LogParameter]
    public bool[] debugOutPins;

    private void Awake() {
        base.Awake();
        main = this;
    }
    private void Update() {
        debugInPins = ios.pinsIn.ToArray();
        debugOutPins = ios.pinsOut.ToArray();
        realtimeInfo.inputs = ios.pinsIn.ToArray();
        realtimeInfo.outputs = ios.pinsOut.ToArray();
    }

    public  IEnumerator SetIO(int index, bool active, Mission context) {
        using (context.EnterStatusScope("Waiting for IOs")) {
            while (!ios.ready) {
                yield return new WaitForSecondsRealtime(0.1f);
            }
        }
        if(index < 0 || index >= ios.pinsOut.Length) {
            while (true) {
                yield return context.WaitForErrorResolve("Index out of range");
            }
        }
        ios.pinsOut[index] = active;

        yield return ios.SyncOutputs();
        
    }
    public  IEnumerator GetIO(int index, Action<bool> callback, Mission context) {
        using (context.EnterStatusScope("Waiting for IOs")) {
            while (!ios.ready) {
                yield return new WaitForSecondsRealtime(0.1f);
            }
        }
        yield return ios.SyncInputs();

        if (index < 0 || index > ios.pinsIn.Length) {
            while (true) {
                yield return context.WaitForErrorResolve("Index out of range");
            }
        }
        callback(ios.pinsIn[index]);
    }


    public override void OnStop() {
        base.OnStop();
    }

    public override void ExecuteRealtimeCommand(DateTime sendTime, IORealtimeControll cmd) {
        Debug.Log(JsonUtility.ToJson(cmd, true));
        for (int i = 0; i < cmd.addresses.Count; i++) {
            if(cmd.addresses[i] < ios.pinsOut.Length) {
                ios.pinsOut[cmd.addresses[i]] = cmd.values[i];
            }
        }
    }

#endif

    #region commands
    [CommandCathegory("IO")]
    [CommandName("Set IO")]
    public class SetIOCommand : MissionCommand {
        [BlockParameter("Index", BlockParameterType.Int)]
        [SerializeParameter(0)]
        public int index;
        [BlockParameter("Active", BlockParameterType.Toggle)]
        [SerializeParameter(1)]
        public bool active;
        public SetIOCommand() { }
       
#if ROBOT
        protected override IEnumerator ExecuteSelf(Mission context) {
            using (context.EnterStatusScope("SetIO")) {

                yield return IOModule.main.SetIO(index, active, context);
            }
        }
#endif



    }


    [System.Serializable]
    [CommandCathegory("IO")]
    [CommandName("Get IO")]
    public class GetIOCommand : MissionCommand {
        [BlockParameter("Index", BlockParameterType.Int)]
        [SerializeParameter(0)]
        public int index;
        [SerializeParameter(1)]
        public string variableName;

        public GetIOCommand() { }
        public GetIOCommand(int index, string variableName) {
            this.index = index;
            this.variableName = variableName;
           
        }

#if ROBOT
        protected override IEnumerator ExecuteSelf(Mission context) {
            bool value = false;
            using (context.EnterStatusScope("GetIO")) {
                yield return IOModule.main.GetIO(index, delegate (bool val) { value = val; }, context);
                yield return new SetVariableCommand(variableName, value ? "true" : "false").Execute(context);
            }
        }

#endif

        protected override void SerializeContent(JsonTextWriter writer) {

        }


        protected override void DeserializeContent(JsonReader reader) {

        }

#if UI
        public TMP_Dropdown variableDropdown;

        public override void Compile() {
            base.Compile();
            try {
                variableName = MissionEditor.main.variables[variableDropdown.value].name;
            } catch (Exception e) {
                Debug.LogException(e);
            }
        }
    

        public override void Decompile() {
            variableDropdown = uiBlock.AddDrowdownField(null, MissionEditor.main.variables.Select(val => val.name).ToArray(), MissionEditor.main.variables.FindIndex(val => val.name == variableName));
            base.Decompile();
        }

#endif

    }

    #endregion
}
