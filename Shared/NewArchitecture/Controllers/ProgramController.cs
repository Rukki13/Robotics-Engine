using System.Collections.Generic;
using System;
using UnityEngine;
using System.Collections;
using Newtonsoft.Json.Linq;
using System.ComponentModel;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using static ProgramExecution2;
using System.Reflection;
using UnityEngine.Profiling;
using UnityEditor.PackageManager.UI;

[Serializable]
public class ProgramControll {
    //public bool playing { get { return target.IsPlaying(); } }
    //
    //public bool play { set { } }
    //public bool pause { set { } }
    //public bool stop { set { } }
    //
    //
    //public List<string> queue { get { return target.Queue(); } }
    //
    //public List<string> availablePrograms { get { return target.AvailablePrograms(); } }
    //
    //public string activeProgram;
    //
    //public ProgramControll() {
    //
    //}
    //
    //IProgramControll target;
    //
    //public ProgramControll(IProgramControll target) {
    //    this.target = target;
    //}


}


public interface IProgramControll {

    public bool IsPlaying();
    public void Play();
    public void Pause();

    public List<string> AvailablePrograms();
    public List<string> GetQueue();

    public void ClearQueue();
    public void AddProgramToQueueByName(string name);

    public string Status();

    public string ActiveProgram();
}


[Serializable]
public class ProgramRequest {
    public string name;
    public string serialized;
}
public class ProgramController : RobotController , IProgramControll {

    [NonSerialized]
    public RobotProgram activeProgram;


    [RealtimeControll("Add Program To Queue", ValueDisplayType.None)]
    public string addProgramToQueue { set { lock (queue) { queue.Add(value); } } }
    [RealtimeControll("Add Program To Queue By Name", ValueDisplayType.None)]
    public string addProgramToQueueByName { set { lock (queue) { queue.Add(value); } } }

    [RealtimeControll("Play", ValueDisplayType.Default)]
    public bool play { set { isPlaying = value; } }


    [RealtimeControll("", ValueDisplayType.Default)]
    public ProgramControll programControll;

    [Realtime(Realtime.RealtimeLevel.Always)]
    public List<string> queue = new List<string>();

    [Realtime(Realtime.RealtimeLevel.Always)]
    public List<string> availablePrograms;

    [Realtime(Realtime.RealtimeLevel.Always)]
    public string activeProgramName;
    [Realtime(Realtime.RealtimeLevel.Always)]
    public bool isPlaying;

    [Realtime(Realtime.RealtimeLevel.Always)]
    public string programStatus;


    public static Dictionary<int, ProgramController> contextLookup = new Dictionary<int, ProgramController>();
    public Dictionary<int, Stack<ProgramInstruction>> callStackLookup = new Dictionary<int, Stack<ProgramInstruction>>();
    public List<Thread> activeThreads = new List<Thread>();

    [RealtimeControll("OnlyStep", ValueDisplayType.Default)]
    public bool onlyStep;
    [RealtimeControll("Step", ValueDisplayType.Default)]
    public bool doStep;


    bool initialized = false;
    FileManager.FolderWatch fileWatch;
    public override void Initialize() {
        base.Initialize();
        initialized = true;

    }

    public List<string> GetAvailablePrograms() {
        return availablePrograms;
    }


    bool IProgramControll.IsPlaying() {
        return isPlaying;
    }

    public void Play() {
        AgvClient.main.StartCoroutine(AgvClient.main.RealtimeCommand(new RealtimeControllCommand<bool>(id, nameof(play), true)));
    }

    public void Pause() {
        if(ownership == Ownership.Remote) {
            AgvClient.main.StartCoroutine(AgvClient.main.RealtimeCommand(new RealtimeControllCommand<bool>(id, nameof(play), false)));
        }
    }

    void IProgramControll.ClearQueue() {
        throw new NotImplementedException();
    }

    public void AddProgramToQueueByName(string programName) {
        if (ownership == Ownership.Remote) {
            AgvClient.main.StartCoroutine(AgvClient.main.RealtimeCommand(new RealtimeControllCommand<string>(id, nameof(addProgramToQueueByName), programName)));
        }
    }
    List<string> IProgramControll.AvailablePrograms() {
        return availablePrograms;
    }

    List<string> IProgramControll.GetQueue() {
        return queue;
    }


    string IProgramControll.Status() {
        return programStatus;
    }

    string IProgramControll.ActiveProgram() {
        return activeProgramName;
    }

    public void Stop() {
        lock (activeThreads) {
            for (int i = 0; i < activeThreads.Count; i++) {
                try {
                    activeThreads[i].Abort();
                } catch (Exception e) {
                    Debug.Log(e.Message);
                }
            }
            activeThreads.Clear();
        }
    }
    
    void Update() {

       

        if(ownership == Ownership.Local && initialized) { //todo add watch to program folder
            if (activeProgram == null) {
                lock (queue) {
                    if (queue.Count > 0) {
                        string nextProgramName = queue[0];
                        queue.RemoveAt(0);
                        RunProgram(nextProgramName);
                    }
                }
            }
            if (fileWatch == null || fileWatch.changes) {
                fileWatch = FileManager.main.AddWatch("Programs");

                fileWatch.changes = false;
                availablePrograms = FileManager.main.ListFiles("Programs", new string[] { "tpp" }).files.Select(val => val.name).ToList();
            }
        }
    }



    void RunProgram(string programName) {

        RobotProgram loadedProgram = null;
        try {

            loadedProgram = RobotProgram.Deserialize(  FileManager.main.LoadFile("Programs/" + programName + ".tpp") );
            RunProgram(loadedProgram);
        } catch(Exception e) {
            Debug.LogException(e);
        }
    }
    [NonSerialized]
    public RobotConrigurationRoot configuration;

    void RunProgram(RobotProgram program) {
        configuration = GetComponent<RobotConrigurationRoot>();

        var sampler = UnityEngine.Profiling.CustomSampler.Create("teest");
        Thread t = null;
        t = new Thread(delegate () {
            Profiler.BeginThreadProfiling("MyThreads", "Program Thread " + program.name);
            sampler.Begin();

            ProgramController.contextLookup.Add(Thread.CurrentThread.ManagedThreadId, this);
            this.callStackLookup.Add(Thread.CurrentThread.ManagedThreadId, new Stack<ProgramInstruction>());
            try {
                program.ExecuteInstruction();
            } catch (Exception e) {
                Debug.LogException(e);
            } finally {
                activeProgram = null;
                activeProgramName = "";
                lock (activeThreads) {
                    activeThreads.Remove(t);
                }
                sampler.End();
                Profiler.EndThreadProfiling();

            }


        });
        lock (activeThreads) {
            activeThreads.Add(t);
        }

        activeProgramName = program.name;
        activeProgram = program;
        t.Start();
    }

    protected override void OnDestroy() {
        base.OnDestroy();
        FileManager.main.RemoveWatch(fileWatch);
    }




    [ExportFunction("Pause")]
    public void PauseProgram() {
        
    }
  
    [ExportFunction("Show Popup")]
    public bool ShowPopup([ExportParameter("Title")] string title, [ExportParameter("Message")] string message) {

        return true;
    }

    [ExportFunction("Show Popup with Image")]
    public bool ShowPopupImage([ExportParameter("Title")] string title, [ExportParameter("Message")] string message, [ExportParameter("Image")] Texture2D image) {
        return true;
    }

    [ExportFunction("Log")]
    public void Log([ExportParameter("Message")] string message) {
        Debug.Log(message);
    }
    [ExportFunction("Throw Error")]
    public void ThrowError([ExportParameter("Message")] string message) {
        throw new Exception(message);
    }


    [ExportFunction("TryCatch")]
    public void TryCatch([ExportParameter("Try")] List<RobotInstruction> instructions, [ExportParameter("Catch")] List<RobotInstruction> catchInstructions) {
        try {
            for (int j = 0; j < instructions.Count; j++) {
                instructions[j].Execute();
            }
        } catch (Exception e) {
            Debug.LogException(e);
            for (int j = 0; j < catchInstructions.Count; j++) {
                catchInstructions[j].Execute();
            }
        }
    }

}


public abstract class ProgramInstruction {


    public ProgramController context;

    public object ExecuteInstruction() {
        //Enter Callstack
        this.context = ProgramController.contextLookup[Thread.CurrentThread.ManagedThreadId];
        var callStack = context.callStackLookup[Thread.CurrentThread.ManagedThreadId];
        callStack.Push(this);
        try {

            //Wait for Debugger Step
            if (context.onlyStep) {
                while (!context.doStep) {
                    Thread.Sleep(1);
                }
                context.doStep = false;
            }


            //ExecuteInstruction

            return Execute();

            //Exception exception = null;
            //try {
            //    returnValue = Execute();
            //} catch (Exception e) {
            //    exception = e;
            //}

            ////Handle TryCatch
            //if(exception != null) {
            //    var callstackList = callStack.ToList();
            //    for (int i = callstackList.Count - 2; i >= 0; i--) {
            //        var tryCatchCaller = callstackList[i];
            //        if (tryCatchCaller.GetType() == typeof(ProgramFunction) &&
            //               ((ProgramFunction)tryCatchCaller).targetComponent.GetType() == typeof(ProgramController) &&
            //               ((ProgramFunction)tryCatchCaller).method.Name == nameof(ProgramController.TryCatch)) {
            //            Debug.LogError("Program ending exception");
            //            break;
            //        }
            //    }
            //    throw exception;
            //}

        } finally {
            //Exit Callstack
            callStack.Pop();
        }
    }

    protected abstract object Execute();



}


public class ProgramExecution2 : MonoBehaviour {
    public class RobotInstruction {
        public RobotInstruction caller;
        public object target;
        public string methodName;
        public object[] parameters;
        ProgramExecution2 context;
        public RobotInstruction(object target, string methodName, params object[] parameters) {
            this.target = target;
            this.methodName = methodName;
            this.parameters = parameters;
        }
        public object Execute() {
            this.context = threadLookup[Thread.CurrentThread.ManagedThreadId];
            caller = currentCaller[Thread.CurrentThread.ManagedThreadId];
            currentCaller[Thread.CurrentThread.ManagedThreadId] = this;
            Debug.Log("start Execute " + methodName);

            if (context.onlyStep) {
                while (!context.step) {
                    Thread.Sleep(1);
                }
                context.step = false;
            }
            if (target == null) {
                throw new Exception($"target not set!");
            }
            var method = target.GetType().GetMethod(methodName, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            object returnValue = null;
            if (method != null) {
                Exception exception = null;
                try {
                    returnValue = method.Invoke(target, parameters);
                } catch (Exception e) {
                    exception = e;
                } finally {
                    currentCaller[Thread.CurrentThread.ManagedThreadId] = this;
                }
                if (exception != null) {
                    var tryCatchCaller = caller;
                    while (tryCatchCaller != null) {
                        if (tryCatchCaller.target.GetType() == typeof(ProgramExecution2) && tryCatchCaller.methodName == nameof(ProgramExecution2.TryCatch)) {
                            break;
                        }
                        tryCatchCaller = tryCatchCaller.caller;
                    }
                    if (tryCatchCaller == null) {
                        Debug.LogError("Program ending exception");
                    }
                    throw exception;
                }

            } else {
                throw new Exception($"Could not find Method '{methodName}'!");
            }
            Debug.Log("end Execute " + methodName);
            return returnValue;
        }
    }
    static Dictionary<int, ProgramExecution2> threadLookup = new Dictionary<int, ProgramExecution2>();
    static Dictionary<int, RobotInstruction> currentCaller = new Dictionary<int, RobotInstruction>();
    public List<Thread> threads = new List<Thread>();
    public void Start() {
        var i = new RobotInstruction(this, nameof(TestLoop), 5, new List<RobotInstruction>() {

new RobotInstruction(this, nameof(TryCatch), new List<RobotInstruction>() {
new RobotInstruction(this, nameof(Sleep), 1),
new RobotInstruction(this, nameof(Log), "asdf"),
new RobotInstruction(this, nameof(Error), "tryInstrucion")
},new List<RobotInstruction>() {
new RobotInstruction(this, nameof(Log), "caught")
})
});
        i = new RobotInstruction(this, nameof(TryCatch), new List<RobotInstruction>() {
new RobotInstruction(this, nameof(Parallel), new List<RobotInstruction>() {
new RobotInstruction(this, nameof(TestLoop), 5, new List<RobotInstruction>() {
new RobotInstruction(this, nameof(Sleep), 1),
new RobotInstruction(this, nameof(Error), "error")
}),
},
new List<RobotInstruction>() {
new RobotInstruction(this, nameof(TestLoop), 5, new List<RobotInstruction>() {
new RobotInstruction(this, nameof(Sleep), 1),
})
})
},

        new List<RobotInstruction>() {
new RobotInstruction(this, nameof(Log), "caught"),
new RobotInstruction(this, nameof(Error), "error2")
        });
        //i = new RobotInstruction(this, nameof(Parallel), new List<RobotInstruction>() {
        //
        //
        // new RobotInstruction(this, nameof(TestLoop), 5, new List<RobotInstruction>() {
        // new RobotInstruction(this, nameof(Sleep), 1),
        // new RobotInstruction(this, nameof(Error), "asdf1"),
        // }),
        //},
        // new List<RobotInstruction>() {
        // new RobotInstruction(this, nameof(TestLoop), 5, new List<RobotInstruction>() {
        // new RobotInstruction(this, nameof(Sleep), 1),
        // new RobotInstruction(this, nameof(Log), "asdf2"),
        // })
        //
        //
        // });
        Thread t = new Thread(delegate () {
            threadLookup.Add(Thread.CurrentThread.ManagedThreadId, this);
            currentCaller.Add(Thread.CurrentThread.ManagedThreadId, null);
            try {
                i.Execute();
            } catch (Exception e) {
                Debug.LogException(e);
                threadLookup.Remove(Thread.CurrentThread.ManagedThreadId);
                currentCaller.Remove(Thread.CurrentThread.ManagedThreadId);
            }
        });
        t.Start();
        threads.Add(t);
    }
    private void OnApplicationQuit() {
        OnDestroy();
    }
    private void OnDestroy() {
        for (int i = 0; i < threads.Count; i++) {
            try {
                threads[i].Abort();
            } catch (Exception e) {
                Debug.LogException(e);
            }
        }
    }

    public bool onlyStep;
    public bool step;

    public void TestLoop(int count, List<RobotInstruction> instructions) {
        for (int i = 0; i < count; i++) {
            for (int j = 0; j < instructions.Count; j++) {
                instructions[j].Execute();
            }
        }
    }
    public void Sleep(float seconds) {
        Thread.Sleep(Mathf.RoundToInt(1000 * seconds));
    }
    public void Log(string message) {
        Debug.Log(message);
    }
    public void Error(string message) {
        throw new Exception(message);
    }
    public void TryCatch(List<RobotInstruction> instructions, List<RobotInstruction> catchInstructions) {
        try {
            for (int j = 0; j < instructions.Count; j++) {
                instructions[j].Execute();
            }
        } catch (Exception e) {
            Debug.LogException(e);
            for (int j = 0; j < catchInstructions.Count; j++) {
                catchInstructions[j].Execute();
            }
        }
    }
    public void Parallel(List<RobotInstruction> instructions1, List<RobotInstruction> instructions2) {
        var context = threadLookup[Thread.CurrentThread.ManagedThreadId];
        var caller = currentCaller[Thread.CurrentThread.ManagedThreadId];
        Exception e1 = null;
        Exception e2 = null;
        Thread t1 = new Thread(delegate () {
            threadLookup.Add(Thread.CurrentThread.ManagedThreadId, context);
            currentCaller.Add(Thread.CurrentThread.ManagedThreadId, caller);
            try {
                for (int j = 0; j < instructions1.Count; j++) {
                    instructions1[j].Execute();
                }
            } catch (Exception e) {
                Debug.LogException(e);
                e1 = e;
            } finally {
                threadLookup.Remove(Thread.CurrentThread.ManagedThreadId);
                currentCaller.Remove(Thread.CurrentThread.ManagedThreadId);
            }
        });
        Thread t2 = new Thread(delegate () {
            threadLookup.Add(Thread.CurrentThread.ManagedThreadId, context);
            currentCaller.Add(Thread.CurrentThread.ManagedThreadId, caller);
            try {
                for (int j = 0; j < instructions2.Count; j++) {
                    instructions2[j].Execute();
                }
            } catch (Exception e) {
                Debug.LogException(e);
                e2 = e;
            } finally {
                threadLookup.Remove(Thread.CurrentThread.ManagedThreadId);
                currentCaller.Remove(Thread.CurrentThread.ManagedThreadId);
            }

        });
        t1.Start();
        t2.Start();
        threads.Add(t1);
        threads.Add(t2);
        Exception exception = null;
        while (true) {
            if (!t1.IsAlive && !t2.IsAlive) {
                break;
            }
            if (e1 != null) {
                Debug.LogError("Thread1 has exception");
                exception = e1;
                break;
            }
            if (e2 != null) {
                Debug.LogError("Thread2 has exception");
                exception = e2;
                break;
            }
            Thread.Sleep(1);
        }
        if (exception != null) {
            t1.Abort();
            t2.Abort();
        }
        threads.Remove(t1);
        threads.Remove(t2);
        throw exception;

    }
}