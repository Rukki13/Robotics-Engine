using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;


public abstract class Driver : RobotBehaviour, IDriver {

    Action routine;
    int interval;
    protected void StartAsyncRoutine(int interval, Action routine) {
        if (asyncThread == null) {
            this.interval = interval;
            this.routine = routine;
            asyncThread = new Thread(UpdateLoop);
            asyncThread.Start();
        } else {
            throw new Exception("already started asyncRoutine");
        }
    }

    protected void StopAsyncRoutine() {
        asyncThread?.Abort();
        asyncThread = null;
    }
   
    protected override void OnApplicationQuit() {
        base.OnApplicationQuit();
        StopAsyncRoutine();
    }
    private Thread asyncThread;


    private void UpdateLoop() {
        while (true) {
            try {
                routine.Invoke();
            } catch (Exception e) {
                Debug.LogException(e);
            }
            Thread.Sleep(Mathf.RoundToInt(interval));
        }
    }

   
}

public interface IDriver 
{
    public OperationState state { get { return (this as RobotObject).operationState; } }


}

public interface ILidarDriver : IDriver {

    //public List<LidarDevice> lidarComponents { get; set; }


}

