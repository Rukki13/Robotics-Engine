using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
[Serializable]
public class RobotArmRealtimeInfo : ModuleRealtimeInfo {
    [ModuleRealtimeLevel(ModuleRealtimeInfoLevel.View)]
    public List<float> jointPositions = new List<float>();
    [ModuleRealtimeLevel(ModuleRealtimeInfoLevel.Full)]
    public List<string> programNames = new List<string>();

}
[ModuleName("Arm", "#94E239")]
public abstract class RobotArmModule : Module<RobotArmRealtimeInfo, ModuleRealtimeControllPlaceholder> {
    
#if ROBOT
    public static RobotArmModule main;

    private void Awake() {
        main = this;
    }

    public abstract IEnumerator PlayProgram(string programName, Mission context = null);
    public abstract IEnumerator MoveJoints(List<float> jointPositions, Mission context = null);

#endif

    #region commands
    [CommandCathegory("Arm")]
    [CommandName("PlayProgram")]
    public class PlayProgramCommand : MissionCommand {
        [BlockParameter("Name", BlockParameterType.Text)]
        [SerializeParameter(0)]
        public string programName;

        public PlayProgramCommand() { }
        public PlayProgramCommand(string programName) {
            this.programName = programName;
        }

#if ROBOT
        protected override IEnumerator ExecuteSelf(Mission context) {
            yield return RobotArmModule.main.PlayProgram(programName, context);
        }
#endif

        protected override void SerializeContent(JsonTextWriter writer) {

        }


        protected override void DeserializeContent(JsonReader reader) {


        }
#if UI
        public TMP_Dropdown markerDropdown;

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
