using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
[Serializable]
public class ConveyorRealtimeInfo : ModuleRealtimeInfo {

}
[ModuleName("Conveyor", "#72E052")]
public abstract class ConveyorModule : Module<ConveyorRealtimeInfo, ModuleRealtimeControllPlaceholder>
{
#if ROBOT
    [ModuleInitializationOrder(100)]
    public override void Initialize() {

    }
    protected void Start() {
        
    }
    public abstract IEnumerator HandshakeIn(Mission context = null);
    public abstract IEnumerator HandshakeOut(Mission context = null);
    public abstract IEnumerator BarrierUp(Mission context = null);
    public abstract IEnumerator BarrierDown(Mission context = null);


#endif

    #region commands 


    [CommandCathegory("Conveyor")]
    [CommandName("LoadOnce")]
    public class LoadOnceCommand : MissionCommand {
        public LoadOnceCommand() { }

#if ROBOT
        protected override IEnumerator ExecuteSelf(Mission context) {
            yield return FindObjectOfType<ConveyorModule>(false).HandshakeIn(context);
        }
#endif

        protected override void SerializeContent(JsonTextWriter writer) { }


        protected override void DeserializeContent(JsonReader reader) { }
#if UI

        public override void Compile() {
            base.Compile();
        }

        public override void Decompile() {
            base.Decompile();
        }
#endif
    }



    [CommandCathegory("Conveyor")]
    [CommandName("UnloadOnce")]
    public class UnloadOnceCommand : MissionCommand {
        public UnloadOnceCommand() { }

#if ROBOT
        protected override IEnumerator ExecuteSelf(Mission context) {
            yield return FindObjectOfType<ConveyorModule>(false).HandshakeOut(context);
        }
#endif

        protected override void SerializeContent(JsonTextWriter writer) { }


        protected override void DeserializeContent(JsonReader reader) { }
#if UI

        public override void Compile() {
            base.Compile();
        }

        public override void Decompile() {
            base.Decompile();
        }
#endif
    }

    [CommandCathegory("Conveyor")]
    [CommandName("BarrierUp")]
    public class BarrierUpCommand : MissionCommand {
        public BarrierUpCommand() { }

#if ROBOT
        protected override IEnumerator ExecuteSelf(Mission context) {
            yield return FindObjectOfType<ConveyorModule>(false).BarrierUp(context);
        }
#endif

        protected override void SerializeContent(JsonTextWriter writer) { }


        protected override void DeserializeContent(JsonReader reader) { }
#if UI

        public override void Compile() {
            base.Compile();
        }

        public override void Decompile() {
            base.Decompile();
        }
#endif
    }
    [CommandCathegory("Conveyor")]
    [CommandName("BarrierDown")]
    public class BarrierDownCommand : MissionCommand {
        public BarrierDownCommand() { }

#if ROBOT
        protected override IEnumerator ExecuteSelf(Mission context) {
            yield return FindObjectOfType<ConveyorModule>(false).BarrierDown(context);
        }
#endif

        protected override void SerializeContent(JsonTextWriter writer) { }


        protected override void DeserializeContent(JsonReader reader) { }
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
