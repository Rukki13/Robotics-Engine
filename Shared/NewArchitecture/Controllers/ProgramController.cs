using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using TruOS.Shared;
using TruOS.Shared.Features.AppData;
using UnityEngine;
using UnityEngine.Profiling;

[Serializable]
public class ProgramControll
{
}


public interface IProgramControll
{
    public bool IsPlaying();
    public bool IsPaused();
    public void Play();
    public void Pause();
    public void Stop();

    public List<string> AvailablePrograms();
    public List<string> GetQueue();

    public void ClearQueue();
    public void AddProgramToQueueByName(string name);

    public string Status();

    public string ActiveProgram();
}


[Serializable]
public class ProgramRequest
{
    public string name;
    public string serialized;
}

public class ProgramController : RobotController, IProgramControll
{
    [NonSerialized]
    public RobotProgram activeProgram;

    [RealtimeControll("Add Program To Queue", ValueDisplayType.None)]
    public string addProgramToQueue { set { lock (queue) { queue.Add(value); } } }
    [RealtimeControll("Add Program To Queue By Name", ValueDisplayType.None)]
    public string addProgramToQueueByName { set { lock (queue) { queue.Add(value); } } }

    [RealtimeControll("Play", ValueDisplayType.None)]
    public bool play { set { isPlaying = value; if (value) AppPersistentData.Program.SetState(ProgramState.Playing); } }

    [RealtimeControll("Pause", ValueDisplayType.None)]
    [Realtime(Realtime.RealtimeLevel.Always)]
    public bool pause
    {
        set
        {
            isPaused = value;
            if (activeProgram != null)
                AppPersistentData.Program.SetState(value
                    ? ProgramState.Paused
                    : ProgramState.Playing);
        }
        get { return isPaused; }
    }

    [RealtimeControll("Stop", ValueDisplayType.None)]
    public bool stop { set { ((IProgramControll)this).Stop(); } }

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
    public bool isPaused;

    [Realtime(Realtime.RealtimeLevel.Always)]
    public string programStatus;

    [Realtime(Realtime.RealtimeLevel.Always)]
    public List<ProgramCallstack> callStacks
    {
        get
        {
            if (ownership == Ownership.Local)
            {
                lock (contextLock)
                {
                    return callStackLookup.Select(val => new ProgramCallstack() { guids = val.Value.Select(val => val.guid).Where(val => !string.IsNullOrEmpty(val)).Reverse().ToList() }).ToList();
                }
            }
            else
            {
                return _callStacks;
            }

        }
        set
        {
            if (ownership != Ownership.Local)
            {
                _callStacks = value;
            }
        }
    }

    List<ProgramCallstack> _callStacks;
    [Serializable]
    public class ProgramCallstack
    {
        public List<string> guids = new List<string>();
    }



    [Realtime(Realtime.RealtimeLevel.Always)]
    public Dictionary<int, Stack<ProgramInstruction>> callStackLookup = new Dictionary<int, Stack<ProgramInstruction>>();
    public List<Thread> activeThreads = new List<Thread>();
    public static object threadsLock = new object();

    [RealtimeControll("OnlyStep", ValueDisplayType.None)]
    [Realtime(Realtime.RealtimeLevel.Always)]
    public bool onlyStep;
    [RealtimeControll("Step", ValueDisplayType.None)]
    public bool doStep;

    private bool initialized = false;
    private FileManager.FolderWatch fileWatch;

    public static Dictionary<int, ProgramController> contextLookup = new Dictionary<int, ProgramController>();
    public static object contextLock = new object();
    public static ProgramController GetContext(int threadId)
    {
        lock (contextLock)
        {
            return contextLookup[threadId];
        }
    }
    public static ProgramController GetContext()
    {
        return GetContext(Thread.CurrentThread.ManagedThreadId);
    }

    public static bool WaitPause(Action pauseAction = null)
    {
        var context = GetContext();
        bool wasPaused = false;
        if (context.isPaused)
        {
            pauseAction?.Invoke();
            wasPaused = true;
        }
        while (context.isPaused)
        {
            Thread.Sleep(1);
        }
        return wasPaused;
    }


    public static void AddContext(int threadId, ProgramController context)
    {
        lock (contextLock)
        {
            contextLookup.Add(threadId, context);
        }
    }
    public static void RemoveContext(int threadId)
    {
        lock (contextLock)
        {
            contextLookup.Remove(threadId);
        }
    }
    public static ProgramController GetCallStack(int threadId)
    {
        lock (contextLock)
        {
            return contextLookup[threadId];
        }
    }
    public static void AddCallStack(int threadId, ProgramController context)
    {
        lock (contextLock)
        {
            contextLookup.Add(threadId, context);
        }
    }
    public static void RemoveCallStack(int threadId)
    {
        lock (contextLock)
        {
            contextLookup.Remove(threadId);
        }
    }

    public static bool Paused()
    {
        return GetContext(Thread.CurrentThread.ManagedThreadId).isPaused;
    }
    public override void Initialize()
    {
        base.Initialize();
        initialized = true;
        AppPersistentData.Program.SetState(ProgramState.Stopped);
        AppPersistentData.Program.OnProgramStateRequested += OnProgramStateRequested;
    }

    public List<string> GetAvailablePrograms()
    {
        return availablePrograms;
    }


    bool IProgramControll.IsPlaying()
    {
        return isPlaying;
    }


    bool IProgramControll.IsPaused()
    {
        return isPaused;
    }

    public void Play()
    {
        Cluster.main.StartCoroutine(Cluster.main.RealtimeCommand(new RealtimeControllCommand<bool>(id, nameof(play), true)));
    }

    public void Pause()
    {
        if (ownership == Ownership.Remote)
        {
            Cluster.main.StartCoroutine(Cluster.main.RealtimeCommand(new RealtimeControllCommand<bool>(id, nameof(pause), !isPaused)));
        }
    }

    void IProgramControll.ClearQueue()
    {
        throw new NotImplementedException();
    }

    public void AddProgramToQueueByName(string programName)
    {
        if (ownership == Ownership.Remote)
        {
            Cluster.main.StartCoroutine(Cluster.main.RealtimeCommand(new RealtimeControllCommand<string>(id, nameof(addProgramToQueueByName), programName)));
        }
    }
    List<string> IProgramControll.AvailablePrograms()
    {
        return availablePrograms;
    }

    List<string> IProgramControll.GetQueue()
    {
        return queue;
    }


    string IProgramControll.Status()
    {
        return programStatus;
    }

    string IProgramControll.ActiveProgram()
    {
        return activeProgramName;
    }




    void IProgramControll.Stop()
    {
        if (ownership == Ownership.Local)
        {
            StopExecution();
            var root = robotTransform.FindComponentInParents<RobotConrigurationRoot>();
            var stoppableComponents = root.robotTransform.FindComponentsInChildren<RobotBehaviour>();
            foreach (var item in stoppableComponents)
            {
                try
                {
                    Debug.Log("stop" + item.name);
                    item.StopExecution();
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                }
            }
        }
        else if (ownership == Ownership.Remote)
        {
            Cluster.main.StartCoroutine(Cluster.main.RealtimeCommand(new RealtimeControllCommand<bool>(id, nameof(stop), true)));
        }
    }
    public override void StopExecution()
    {
        base.StopExecution();
        lock (threadsLock)
        {
            queue.Clear();
            for (int i = 0; i < activeThreads.Count; i++)
            {
                try
                {
                    activeThreads[i].Abort();
                }
                catch (Exception e)
                {
                    Debug.Log(e.Message);
                }
            }
            activeThreads.Clear();
        }
        AppPersistentData.Program.SetState(ProgramState.Stopped);
    }

    protected override void Update()
    {
        if (ownership == Ownership.Local && initialized)
        { //todo add watch to program folder
            if (activeProgram == null)
            {
                lock (queue)
                {
                    if (queue.Count > 0)
                    {
                        string nextProgramName = queue[0];
                        queue.RemoveAt(0);
                        RunProgram(nextProgramName);
                    }
                }
            }
            if (fileWatch == null || fileWatch.changes)
            {
                fileWatch = FileManager.main.AddWatch("Programs");

                fileWatch.changes = false;
                availablePrograms = FileManager.main.ListFiles("Programs", new string[] { "tpp" }).files.Select(val => val.name).ToList();
            }
        }
    }


    public string programFunctionGuid;
    void RunProgram(string programName)
    {
        if (programName.Contains(">"))
        {

            programFunctionGuid = programName.Split('>')[1];
            programName = programName.Split('>')[0];
        }
        else
        {
            programFunctionGuid = "";
        }
        RobotProgram loadedProgram = null;
        try
        {

            loadedProgram = RobotProgram.Deserialize(FileManager.main.LoadFile("Programs/" + programName + ".tpp"));
            RunProgram(loadedProgram);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }
    }
    [NonSerialized]
    public RobotConrigurationRoot configuration;

    void RunProgram(RobotProgram program)
    {
        configuration = GetComponent<RobotConrigurationRoot>();

        var sampler = UnityEngine.Profiling.CustomSampler.Create("teest");
        Thread t = null;
        t = new Thread(delegate ()
        {
            isPaused = false;

            Profiler.BeginThreadProfiling("MyThreads", "Program Thread " + program.name);
            sampler.Begin();

            ProgramController.AddContext(Thread.CurrentThread.ManagedThreadId, this);
            lock (ProgramController.contextLock)
            {
                this.callStackLookup.Add(Thread.CurrentThread.ManagedThreadId, new Stack<ProgramInstruction>());
                //callStack = this.callStackLookup[Thread.CurrentThread.ManagedThreadId];
            }


            try
            {

                program.ExecuteInstruction();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
            finally
            {
                ProgramController.RemoveContext(Thread.CurrentThread.ManagedThreadId);
                this.callStackLookup.Remove(Thread.CurrentThread.ManagedThreadId);

                activeProgram = null;
                activeProgramName = "";
                lock (threadsLock)
                {
                    activeThreads.Remove(t);
                }
                lock (queue)
                {
                    if (queue.Count == 0)
                        AppPersistentData.Program.SetState(ProgramState.Stopped);
                }
                sampler.End();
                Profiler.EndThreadProfiling();

            }


        });
        lock (threadsLock)
        {
            activeThreads.Add(t);
        }

        activeProgramName = program.name;
        activeProgram = program;
        t.Start();
    }

    protected override void OnDestroy()
    {
        if (AppPersistentData.Program)
            AppPersistentData.Program.OnProgramStateRequested -= OnProgramStateRequested;
        if (FileManager.main)
            FileManager.main.RemoveWatch(fileWatch);
        ((IProgramControll)this).Stop();
        base.OnDestroy();
    }

    private void OnProgramStateRequested(ProgramState state)
    {
        switch (state)
        {
            case ProgramState.Playing:
                if (isPaused)
                    Pause();
                else
                    Play();
                break;
            case ProgramState.Paused:
                if (!isPaused)
                    Pause();
                break;
            case ProgramState.Stopped:
                ((IProgramControll)this).Stop();
                break;
        }
    }

    [ExportFunction("Pause")]
    public void PauseProgram()
    {

    }

    [ExportFunction("Show Popup")]
    public bool ShowPopup([ExportParameter("Title")] string title, [ExportParameter("Message")] string message)
    {

        return true;
    }

    [ExportFunction("Show Popup with Image")]
    public bool ShowPopupImage([ExportParameter("Title")] string title, [ExportParameter("Message")] string message, [ExportParameter("Image")] Texture2D image)
    {
        return true;
    }

    [ExportFunction("Log")]
    public void Log([ExportParameter("Message")] object message)
    {
        Debug.Log(message?.ToString());
    }
    [ExportFunction("Throw Error")]
    public void ThrowError([ExportParameter("Message")] string message)
    {
        throw new Exception(message);
    }

    [ExportFunction("CallSubProgram")]
    public void CallSubProgram([ExportParameter("programName")] string programName)
    {
        var subProgram = RobotProgram.Deserialize(FileManager.main.LoadFile("Programs/" + programName + ".tpp"));
        subProgram.ExecuteInstruction();
    }



    [ExportFunction("TryCatch")]
    public void TryCatch(
        [ExportParameter("Try", flow = LayoutElement.Flow.Break)] List<ProgramFunction> instructions,

        [ExportParameter("Catch", flow = LayoutElement.Flow.Break)] List<ProgramFunction> catchInstructions)
    {
        try
        {
            for (int j = 0; j < instructions.Count; j++)
            {
                instructions[j].ExecuteInstruction();
            }
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            for (int j = 0; j < catchInstructions.Count; j++)
            {
                catchInstructions[j].ExecuteInstruction();
            }
        }
    }

}


public abstract class ProgramInstruction
{
    public string guid;
    public ProgramController context { get { return ProgramController.contextLookup[Thread.CurrentThread.ManagedThreadId]; } }

    public object ExecuteInstruction()
    {
        //Enter Callstack
        var _context = context;
        Stack<ProgramInstruction> callStack;
        lock (ProgramController.contextLock)
        {
            callStack = context.callStackLookup[Thread.CurrentThread.ManagedThreadId];
        }

        while (true)
        {

            RobotError error = null;
            try
            {
                callStack.Push(this);

                //Wait for Debugger Step
                if (_context.onlyStep && (this as ProgramFunction != null))
                {
                    while (!_context.doStep)
                    {
                        Thread.Sleep(1);
                    }
                    _context.doStep = false;
                }

                //ExecuteInstruction
                object returnValue = null;
                Exception exception = null;
                try
                {
                    returnValue = Execute();
                }
                catch (Exception e)
                {
                    exception = e;
                }

                //Handle TryCatch
                if (exception == null)
                {
                    return returnValue;
                }
                else
                {
                    Debug.LogException(exception);

                    var callstackList = callStack.ToList();

                    bool foundTryCatch = false;
                    for (int i = callstackList.Count - 2; i >= 0; i--)
                    {
                        var tryCatchCaller = callstackList[i];
                        if (tryCatchCaller.GetType() == typeof(ProgramFunction) &&
                                ((ProgramFunction)tryCatchCaller).targetComponent.GetType() == typeof(ProgramController) &&
                                ((ProgramFunction)tryCatchCaller).method.Name == nameof(ProgramController.TryCatch))
                        {
                            foundTryCatch = true;
                            break;
                        }
                    }

                    if (foundTryCatch)
                    {
                        throw exception;
                    }
                    else
                    {
                        if (exception.GetType() == typeof(TargetInvocationException))
                        {
                            error = new RobotError(context, exception.InnerException, delegate () { Debug.Log("DebugClear"); });
                        }
                        else
                        {
                            error = new RobotError(context, exception, delegate () { Debug.Log("DebugClear"); });
                        }

                        while (!error.cleared)
                        {
                            Thread.Sleep(1);
                        }

                        if (this.GetType() == typeof(ProgramFunction) &&
                            ((ProgramFunction)this).targetComponent.GetType() == typeof(ProgramController) &&
                             ((ProgramFunction)this).method.Name == nameof(ProgramController.ThrowError))
                        {
                            return null;
                        }

                    }
                }
            }
            finally
            {
                //Exit Callstack
                callStack.Pop();
                error?.Clear();
            }
        }
    }

    protected abstract object Execute();
}
